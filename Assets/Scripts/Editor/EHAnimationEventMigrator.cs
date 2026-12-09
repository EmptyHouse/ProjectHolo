using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;

using EmptyHouseGames.ProjectHolo.Animation;

namespace EmptyHouseGames.ProjectHolo.EditorTools
{
    /// <summary>
    /// Moves Unity animation events (the ones stored on AnimationClips and fired by the Animator) onto the
    /// EHStateMachine's ClipEvents, which fire inside the game tick. Unity animation events can't be part of rollback:
    /// the Animator decides when they fire, not the simulation.
    ///
    /// For every prefab with an EHStateMachine, every event on the clips of its Animator is converted to an
    /// FAnimationEvent at frame round(time * 60), calling the same method on the same GameObject. Once every prefab is
    /// done, the converted events are removed from the clips so they don't fire twice. Events that couldn't be
    /// converted (no receiver found, unsupported parameter type, clip also used by an Animator without a state machine)
    /// are left on the clip and listed in the report.
    ///
    /// Run "Preview" first: it changes nothing and writes the same report.
    /// </summary>
    public static class EHAnimationEventMigrator
    {
        private const string MenuRoot = "ProjectHolo/Rollback/";
        private const string ReportPath = "Logs/AnimationEventMigration.txt";

        [MenuItem(MenuRoot + "Preview Moving Animation Clip Events")]
        private static void Preview()
        {
            Run(false);
        }

        [MenuItem(MenuRoot + "Move Animation Clip Events To State Machines")]
        private static void Migrate()
        {
            if (!EditorUtility.DisplayDialog("Move animation clip events",
                    "This edits every prefab with an EHStateMachine and removes the moved events from the animation " +
                    "clips. Commit or back up your project first. Run the Preview first to see what will change.",
                    "Move events", "Cancel"))
            {
                return;
            }
            Run(true);
        }

        private class ClipUsage
        {
            // Indices into AnimationUtility.GetAnimationEvents(Clip) that must stay on the clip
            public readonly HashSet<int> KeepEventIndices = new HashSet<int>();
            public bool UsedByStateMachine;
            public readonly List<string> UsedWithoutStateMachineBy = new List<string>();
        }

        private static void Run(bool Apply)
        {
            StringBuilder Report = new StringBuilder();
            Report.AppendLine(Apply ? "=== Moving animation clip events ===" : "=== PREVIEW: nothing is changed ===");
            Dictionary<AnimationClip, ClipUsage> Clips = new Dictionary<AnimationClip, ClipUsage>();
            int Moved = 0, AlreadyThere = 0, Failed = 0;

            string[] PrefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" });
            try
            {
                for (int p = 0; p < PrefabGuids.Length; ++p)
                {
                    string PrefabPath = AssetDatabase.GUIDToAssetPath(PrefabGuids[p]);
                    EditorUtility.DisplayProgressBar("Animation events", PrefabPath, (float)p / PrefabGuids.Length);
                    GameObject PrefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
                    if (!PrefabAsset) continue;

                    // Remember clips played by Animators that have no state machine: their events must stay on the clip
                    foreach (Animator Anim in PrefabAsset.GetComponentsInChildren<Animator>(true))
                    {
                        if (Anim.GetComponent<EHStateMachine>() || !Anim.runtimeAnimatorController) continue;
                        foreach (AnimationClip Clip in Anim.runtimeAnimatorController.animationClips)
                        {
                            GetUsage(Clips, Clip).UsedWithoutStateMachineBy.Add($"{PrefabPath} ({Anim.name})");
                        }
                    }

                    if (PrefabAsset.GetComponentsInChildren<EHStateMachine>(true).Length == 0) continue;

                    GameObject Root = Apply ? PrefabUtility.LoadPrefabContents(PrefabPath) : PrefabAsset;
                    bool PrefabChanged = false;
                    try
                    {
                        foreach (EHStateMachine StateMachine in Root.GetComponentsInChildren<EHStateMachine>(true))
                        {
                            // A state machine from a nested prefab is handled when that prefab itself is processed
                            if (Apply && PrefabUtility.IsPartOfPrefabInstance(StateMachine)) continue;
                            if (!Apply && PrefabUtility.GetCorrespondingObjectFromSource(StateMachine.gameObject) != null) continue;

                            if (ProcessStateMachine(PrefabPath, StateMachine, Apply, Clips, Report,
                                    ref Moved, ref AlreadyThere, ref Failed))
                            {
                                PrefabChanged = true;
                            }
                        }

                        if (Apply && PrefabChanged)
                        {
                            PrefabUtility.SaveAsPrefabAsset(Root, PrefabPath);
                        }
                    }
                    finally
                    {
                        if (Apply) PrefabUtility.UnloadPrefabContents(Root);
                    }
                }

                RemoveMovedEventsFromClips(Clips, Apply, Report);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            if (Apply) AssetDatabase.SaveAssets();

            string Summary = $"{(Apply ? "Moved" : "Would move")} {Moved} events, {AlreadyThere} were already on the " +
                             $"state machine (only removed from the clip), {Failed} could not be moved.";
            Report.Insert(0, Summary + "\n");
            Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
            File.WriteAllText(ReportPath, Report.ToString());
            Debug.Log($"[Animation Events] {Summary} Full report: {Path.GetFullPath(ReportPath)}\n\n{Report}");
        }

        /// <returns>True if the state machine was changed</returns>
        private static bool ProcessStateMachine(string PrefabPath, EHStateMachine StateMachine, bool Apply,
            Dictionary<AnimationClip, ClipUsage> Clips, StringBuilder Report, ref int Moved, ref int AlreadyThere, ref int Failed)
        {
            Animator Anim = StateMachine.GetComponent<Animator>();
            if (!Anim || !Anim.runtimeAnimatorController) return false;

            List<EHAnimClipEvent> ClipEvents = new List<EHAnimClipEvent>(StateMachine.Editor_ClipEvents ?? Array.Empty<EHAnimClipEvent>());
            MonoBehaviour[] Receivers = StateMachine.GetComponents<MonoBehaviour>();
            bool Changed = false;

            foreach (AnimationClip Clip in Anim.runtimeAnimatorController.animationClips.Distinct())
            {
                AnimationEvent[] Events = AnimationUtility.GetAnimationEvents(Clip);
                if (Events.Length == 0) continue;
                ClipUsage Usage = GetUsage(Clips, Clip);
                Usage.UsedByStateMachine = true;

                int ClipFrames = Mathf.RoundToInt(Clip.length / EHTime.FixedDeltaTime);
                for (int i = 0; i < Events.Length; ++i)
                {
                    AnimationEvent Event = Events[i];
                    int Frame = Mathf.RoundToInt(Event.time / EHTime.FixedDeltaTime);
                    if (Clip.isLooping && ClipFrames > 0) Frame %= ClipFrames;
                    string Where = $"{PrefabPath} > {Clip.name} frame {Frame}: {Event.functionName}{DescribeArgument(Event)}";

                    List<(MonoBehaviour Target, MethodInfo Method)> Targets = FindReceivers(Receivers, Event.functionName, out string Problem);
                    if (Targets.Count == 0)
                    {
                        Report.AppendLine($"  NOT MOVED  {Where}  ({Problem})");
                        Usage.KeepEventIndices.Add(i);
                        ++Failed;
                        continue;
                    }

                    foreach ((MonoBehaviour Target, MethodInfo Method) in Targets)
                    {
                        EHAnimClipEvent Entry = ClipEvents.Find(Existing => Existing.Clip == Clip);
                        if (Entry != null && HasMatchingEvent(Entry, Frame, Target, Method.Name))
                        {
                            Report.AppendLine($"  ALREADY    {Where} on {Target.GetType().Name}");
                            ++AlreadyThere;
                            continue;
                        }

                        Report.AppendLine($"  MOVE       {Where} -> {Target.GetType().Name}.{Method.Name}" +
                                          (Clip.isLooping ? " (repeats every loop)" : ""));
                        ++Moved;
                        if (!Apply) continue;

                        if (Entry == null)
                        {
                            Entry = new EHAnimClipEvent
                            {
                                Name = Clip.name,
                                Clip = Clip,
                                AnimationEvents = Array.Empty<FAnimationEvent>(),
                            };
                            ClipEvents.Add(Entry);
                        }

                        UnityEvent NewUnityEvent = new UnityEvent();
                        AddPersistentListener(NewUnityEvent, Target, Method, Event);
                        Entry.AnimationEvents = Entry.AnimationEvents
                            .Append(new FAnimationEvent
                            {
                                EventFrame = Frame,
                                RepeatOnLoop = Clip.isLooping,
                                AnimationEvent = NewUnityEvent,
                            })
                            .OrderBy(AnimEvent => AnimEvent.EventFrame)
                            .ToArray();
                        Changed = true;
                    }
                }
            }

            if (Apply && Changed)
            {
                StateMachine.Editor_ClipEvents = ClipEvents.ToArray();
                EditorUtility.SetDirty(StateMachine);
            }
            return Changed;
        }

        private static void RemoveMovedEventsFromClips(Dictionary<AnimationClip, ClipUsage> Clips, bool Apply, StringBuilder Report)
        {
            Report.AppendLine();
            Report.AppendLine("=== Animation clips ===");
            foreach (KeyValuePair<AnimationClip, ClipUsage> ClipAndUsage in Clips)
            {
                AnimationClip Clip = ClipAndUsage.Key;
                ClipUsage Usage = ClipAndUsage.Value;
                AnimationEvent[] Events = AnimationUtility.GetAnimationEvents(Clip);
                if (Events.Length == 0 || !Usage.UsedByStateMachine) continue;

                string ClipPath = AssetDatabase.GetAssetPath(Clip);
                if (Usage.UsedWithoutStateMachineBy.Count > 0)
                {
                    Report.AppendLine($"  KEEP ALL   {ClipPath}: also played by an Animator without a state machine " +
                                      $"({string.Join(", ", Usage.UsedWithoutStateMachineBy)}). Its events were copied " +
                                      "to the state machine but left on the clip, so they may fire twice. Fix by hand.");
                    continue;
                }
                if (!ClipPath.EndsWith(".anim", StringComparison.OrdinalIgnoreCase))
                {
                    Report.AppendLine($"  KEEP ALL   {ClipPath}: clip is inside an imported file and can't be edited. " +
                                      "Its events were copied to the state machine, so they may fire twice. Fix by hand.");
                    continue;
                }

                AnimationEvent[] Remaining = Events.Where((Event, Index) => Usage.KeepEventIndices.Contains(Index)).ToArray();
                Report.AppendLine($"  CLEAN      {ClipPath}: remove {Events.Length - Remaining.Length} events, keep {Remaining.Length}");
                if (!Apply) continue;
                AnimationUtility.SetAnimationEvents(Clip, Remaining);
                EditorUtility.SetDirty(Clip);
            }
        }

        private static ClipUsage GetUsage(Dictionary<AnimationClip, ClipUsage> Clips, AnimationClip Clip)
        {
            if (!Clips.TryGetValue(Clip, out ClipUsage Usage))
            {
                Usage = new ClipUsage();
                Clips.Add(Clip, Usage);
            }
            return Usage;
        }

        /// <summary>
        /// Unity sends an animation event to every component on the Animator's GameObject that has a method with that
        /// name, taking no parameter or one int/float/string parameter. Find the same receivers.
        /// </summary>
        private static List<(MonoBehaviour, MethodInfo)> FindReceivers(MonoBehaviour[] Components, string MethodName, out string Problem)
        {
            List<(MonoBehaviour, MethodInfo)> Receivers = new List<(MonoBehaviour, MethodInfo)>();
            List<string> Unsupported = new List<string>();
            foreach (MonoBehaviour Component in Components)
            {
                if (!Component) continue;
                MethodInfo[] Candidates = Component.GetType()
                    .GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    .Where(Method => Method.Name == MethodName && Method.GetParameters().Length <= 1)
                    .ToArray();
                if (Candidates.Length == 0) continue;

                MethodInfo Supported = Candidates.FirstOrDefault(Method => IsSupportedParameter(Method));
                if (Supported != null)
                {
                    Receivers.Add((Component, Supported));
                }
                else
                {
                    Unsupported.Add($"{Component.GetType().Name}.{MethodName}({Candidates[0].GetParameters()[0].ParameterType.Name})");
                }
            }

            Problem = Unsupported.Count > 0
                ? "parameter type not supported by UnityEvent: " + string.Join(", ", Unsupported)
                : "no component on this GameObject has this method";
            return Receivers;
        }

        private static bool IsSupportedParameter(MethodInfo Method)
        {
            ParameterInfo[] Parameters = Method.GetParameters();
            if (Parameters.Length == 0) return true;
            Type ParameterType = Parameters[0].ParameterType;
            return ParameterType == typeof(int) || ParameterType == typeof(float) || ParameterType == typeof(string);
        }

        private static void AddPersistentListener(UnityEvent Target, MonoBehaviour Receiver, MethodInfo Method, AnimationEvent Event)
        {
            ParameterInfo[] Parameters = Method.GetParameters();
            if (Parameters.Length == 0)
            {
                UnityEventTools.AddVoidPersistentListener(Target,
                    (UnityAction)Delegate.CreateDelegate(typeof(UnityAction), Receiver, Method));
                return;
            }

            Type ParameterType = Parameters[0].ParameterType;
            if (ParameterType == typeof(int))
            {
                UnityEventTools.AddIntPersistentListener(Target,
                    (UnityAction<int>)Delegate.CreateDelegate(typeof(UnityAction<int>), Receiver, Method), Event.intParameter);
            }
            else if (ParameterType == typeof(float))
            {
                UnityEventTools.AddFloatPersistentListener(Target,
                    (UnityAction<float>)Delegate.CreateDelegate(typeof(UnityAction<float>), Receiver, Method), Event.floatParameter);
            }
            else if (ParameterType == typeof(string))
            {
                UnityEventTools.AddStringPersistentListener(Target,
                    (UnityAction<string>)Delegate.CreateDelegate(typeof(UnityAction<string>), Receiver, Method), Event.stringParameter);
            }
        }

        private static bool HasMatchingEvent(EHAnimClipEvent Entry, int Frame, UnityEngine.Object Target, string MethodName)
        {
            if (Entry.AnimationEvents == null) return false;
            foreach (FAnimationEvent Existing in Entry.AnimationEvents)
            {
                // Allow one frame of difference: events moved by hand may have been rounded differently
                if (Existing.AnimationEvent == null || Mathf.Abs(Existing.EventFrame - Frame) > 1) continue;
                for (int i = 0; i < Existing.AnimationEvent.GetPersistentEventCount(); ++i)
                {
                    if (Existing.AnimationEvent.GetPersistentTarget(i) == Target &&
                        Existing.AnimationEvent.GetPersistentMethodName(i) == MethodName)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private static string DescribeArgument(AnimationEvent Event)
        {
            if (!string.IsNullOrEmpty(Event.stringParameter)) return $"(\"{Event.stringParameter}\")";
            if (Event.intParameter != 0) return $"({Event.intParameter})";
            if (Event.floatParameter != 0) return $"({Event.floatParameter})";
            return "()";
        }
    }
}
