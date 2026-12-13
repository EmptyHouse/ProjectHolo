using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

using EmptyHouseGames.ProjectHolo.Animation;

namespace EmptyHouseGames.ProjectHolo.EditorTools
{
    /// <summary>
    /// Moves the legacy per-prefab EHStateMachine.ClipEvents (UnityEvents at a frame) onto the animation clips as Unity
    /// animation events, where the baker picks them up (EHBakedAnimationSet.Events) and EHStateMachine fires them.
    ///
    /// Each persistent call becomes one AnimationEvent at time frame / 60, calling the same method by name with the same
    /// argument. Unity animation events reach components on the actor's own GameObject only, so a call targeting another
    /// object, or using an argument type an animation event can't pass, is not moved: that prefab keeps its ClipEvents
    /// and the report lists why. Only the first ClipEvents entry of a clip ever played, so later duplicates are skipped
    /// unless a fix below says where they belong.
    ///
    /// Run "Preview" first: it changes nothing and writes the same report to Logs/AnimationEventMigration.txt.
    /// </summary>
    public static class EHAnimationEventMigrator
    {
        private const string MenuRoot = "ProjectHolo/Animation/";
        private const string ReportPath = "Logs/AnimationEventMigration.txt";

        /// <summary>
        /// Known mistakes in the old ClipEvents, fixed while moving (agreed with the user)
        /// </summary>
        private struct FMigrationFix
        {
            public string Prefab;
            public string Clip;
            public string Method;
            // Only applies to a duplicate entry of Clip (one that never played)
            public bool DuplicateEntry;
            // Null keeps the clip
            public string NewClip;
            // -1 keeps the frame
            public int NewFrame;
            public string Reason;
        }

        private static readonly FMigrationFix[] Fixes =
        {
            new FMigrationFix
            {
                Prefab = "InaPortal", Clip = "InaPortal_Explode", Method = "OnDespawnPortal", NewFrame = 25,
                Reason = "frame 45 is past the end of the 25 frame clip, so the portal never despawned",
            },
            new FMigrationFix
            {
                Prefab = "CharacterGawrGura", Clip = "Gura_SWalkB_Start", Method = "OnBeginWalkForward", DuplicateEntry = true,
                NewClip = "Gura_SWalkF_Start", NewFrame = -1,
                Reason = "the entry pointed at the walk back clip by mistake and never played",
            },
        };

        [MenuItem(MenuRoot + "Preview Moving State Machine Events To Clips")]
        private static void Preview()
        {
            Run(false);
        }

        [MenuItem(MenuRoot + "Move State Machine Events To Clips")]
        private static void Migrate()
        {
            if (!EditorUtility.DisplayDialog("Move state machine events to clips",
                    "This adds animation events to the clips, clears ClipEvents on every prefab with an EHStateMachine and " +
                    "rebakes all animation sets. Commit or back up first, and run the Preview to see what will change.",
                    "Move events", "Cancel"))
            {
                return;
            }
            Run(true);
        }

        private class FPrefabWork
        {
            public string Path;
            public bool CanClear = true;
        }

        private static void Run(bool Apply)
        {
            StringBuilder Report = new StringBuilder();
            Report.AppendLine(Apply ? "=== Moving state machine events to clips ===" : "=== PREVIEW: nothing is changed ===");
            var NewEventsByClip = new Dictionary<AnimationClip, List<AnimationEvent>>();
            var Prefabs = new List<FPrefabWork>();
            int Moved = 0, Skipped = 0, Problems = 0;

            string[] PrefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" });
            try
            {
                for (int p = 0; p < PrefabGuids.Length; ++p)
                {
                    string PrefabPath = AssetDatabase.GUIDToAssetPath(PrefabGuids[p]);
                    EditorUtility.DisplayProgressBar("Animation events", PrefabPath, (float)p / PrefabGuids.Length);
                    GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
                    if (!Prefab) continue;
                    foreach (EHStateMachine StateMachine in Prefab.GetComponentsInChildren<EHStateMachine>(true))
                    {
                        // A state machine from a nested prefab is handled with the prefab it comes from
                        if (PrefabUtility.GetCorrespondingObjectFromSource(StateMachine) != null) continue;
                        if (StateMachine.Editor_ClipEvents == null || StateMachine.Editor_ClipEvents.Length == 0) continue;

                        Report.AppendLine();
                        Report.AppendLine($"{PrefabPath} ({StateMachine.name})");
                        FPrefabWork Work = new FPrefabWork { Path = PrefabPath };
                        Prefabs.Add(Work);
                        CollectStateMachine(Prefab.name, StateMachine, Work, NewEventsByClip, Report, ref Moved, ref Skipped, ref Problems);
                        if (!Work.CanClear) Report.AppendLine("  !! ClipEvents are kept on this prefab: fix the problems above by hand");
                    }
                }

                Report.AppendLine();
                Report.AppendLine("=== Clips ===");
                foreach (KeyValuePair<AnimationClip, List<AnimationEvent>> ClipEvents in NewEventsByClip)
                {
                    AddEventsToClip(ClipEvents.Key, ClipEvents.Value, Apply, Report);
                }

                if (Apply)
                {
                    foreach (FPrefabWork Work in Prefabs.Where(Work => Work.CanClear))
                    {
                        ClearClipEvents(Work.Path);
                    }
                    AssetDatabase.SaveAssets();
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            string Summary = $"{(Apply ? "Moved" : "Would move")} {Moved} events to clips, skipped {Skipped} that never " +
                             $"played, {Problems} could not be moved.";
            Report.Insert(0, Summary + "\n");
            Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
            File.WriteAllText(ReportPath, Report.ToString());
            string Message = $"[Animation Events] {Summary} Full report: {Path.GetFullPath(ReportPath)}\n\n{Report}";
            if (Problems > 0) Debug.LogError(Message);
            else Debug.Log(Message);

            // The baker reads the clips' events: rebake so the sets carry them
            if (Apply) EHAnimationBaker.BakeAll();
        }

        private static void CollectStateMachine(string PrefabName, EHStateMachine StateMachine, FPrefabWork Work,
            Dictionary<AnimationClip, List<AnimationEvent>> NewEventsByClip, StringBuilder Report,
            ref int Moved, ref int Skipped, ref int Problems)
        {
            MonoBehaviour[] Components = StateMachine.GetComponents<MonoBehaviour>();
            var Receivers = new List<EHAnimationEventBinder.FReceiver>();
            var SeenClips = new HashSet<AnimationClip>();
            SerializedObject Serialized = new SerializedObject(StateMachine);
            SerializedProperty Entries = Serialized.FindProperty("ClipEvents");

            for (int e = 0; e < Entries.arraySize; ++e)
            {
                SerializedProperty Entry = Entries.GetArrayElementAtIndex(e);
                AnimationClip EntryClip = Entry.FindPropertyRelative("Clip").objectReferenceValue as AnimationClip;
                SerializedProperty AnimEvents = Entry.FindPropertyRelative("AnimationEvents");
                if (!EntryClip)
                {
                    Report.AppendLine($"  SKIP       entry {e}: no clip assigned ({AnimEvents.arraySize} events never played)");
                    Skipped += AnimEvents.arraySize;
                    continue;
                }
                bool IsDuplicate = !SeenClips.Add(EntryClip);

                for (int a = 0; a < AnimEvents.arraySize; ++a)
                {
                    SerializedProperty AnimEvent = AnimEvents.GetArrayElementAtIndex(a);
                    int EventFrame = AnimEvent.FindPropertyRelative("EventFrame").intValue;
                    bool RepeatOnLoop = AnimEvent.FindPropertyRelative("RepeatOnLoop").boolValue;
                    SerializedProperty Calls = AnimEvent.FindPropertyRelative("AnimationEvent.m_PersistentCalls.m_Calls");
                    for (int c = 0; c < Calls.arraySize; ++c)
                    {
                        SerializedProperty Call = Calls.GetArrayElementAtIndex(c);
                        UnityEngine.Object Target = Call.FindPropertyRelative("m_Target").objectReferenceValue;
                        string Method = Call.FindPropertyRelative("m_MethodName").stringValue;
                        int Mode = Call.FindPropertyRelative("m_Mode").intValue;
                        SerializedProperty Args = Call.FindPropertyRelative("m_Arguments");
                        string Where = $"{EntryClip.name} frame {EventFrame}: {(Target ? Target.GetType().Name : "null")}.{Method}";

                        AnimationClip Clip = EntryClip;
                        int Frame = EventFrame;
                        string FixNote = "";
                        bool Fixed = false;
                        foreach (FMigrationFix Fix in Fixes)
                        {
                            if (Fix.Prefab != PrefabName || Fix.Clip != EntryClip.name || Fix.Method != Method ||
                                Fix.DuplicateEntry != IsDuplicate)
                            {
                                continue;
                            }
                            if (Fix.NewClip != null)
                            {
                                AnimationClip NewClip = FindControllerClip(StateMachine, Fix.NewClip);
                                if (!NewClip)
                                {
                                    Report.AppendLine($"  PROBLEM    {Where}: fix wants clip {Fix.NewClip}, which the controller doesn't have");
                                    break;
                                }
                                Clip = NewClip;
                            }
                            if (Fix.NewFrame >= 0) Frame = Fix.NewFrame;
                            FixNote = $"  [FIXED -> {Clip.name} frame {Frame}: {Fix.Reason}]";
                            Fixed = true;
                            break;
                        }

                        if (IsDuplicate && !Fixed)
                        {
                            Report.AppendLine($"  SKIP       {Where}: a second ClipEvents entry for this clip, which never played");
                            ++Skipped;
                            continue;
                        }
                        if (Call.FindPropertyRelative("m_CallState").intValue == 0)
                        {
                            Report.AppendLine($"  SKIP       {Where}: the call was turned off");
                            ++Skipped;
                            continue;
                        }

                        string Problem = null;
                        if (!Target) Problem = "no target";
                        else if (!(Target is MonoBehaviour TargetComponent) || TargetComponent.gameObject != StateMachine.gameObject)
                        {
                            Problem = $"targets {Target.name} ({Target.GetType().Name}), not a component on the actor's own " +
                                      "GameObject, which is all an animation event reaches";
                        }
                        else if (!AssetDatabase.GetAssetPath(Clip).EndsWith(".anim", StringComparison.OrdinalIgnoreCase))
                        {
                            Problem = "the clip is inside an imported file and can't be edited";
                        }

                        AnimationEvent NewEvent = new AnimationEvent
                        {
                            time = Frame * EHTime.FixedDeltaTime,
                            functionName = Method,
                            stringParameter = "",
                        };
                        // UnityEngine.Events.PersistentListenerMode
                        switch (Mode)
                        {
                            case 1: break;
                            case 2: NewEvent.objectReferenceParameter = Args.FindPropertyRelative("m_ObjectArgument").objectReferenceValue; break;
                            case 3: NewEvent.intParameter = Args.FindPropertyRelative("m_IntArgument").intValue; break;
                            case 4: NewEvent.floatParameter = Args.FindPropertyRelative("m_FloatArgument").floatValue; break;
                            case 5: NewEvent.stringParameter = Args.FindPropertyRelative("m_StringArgument").stringValue; break;
                            default: Problem ??= $"argument mode {Mode} (bool or dynamic) can't be passed by an animation event"; break;
                        }

                        if (Problem == null)
                        {
                            FBakedEvent Probe = new FBakedEvent { FunctionName = Method };
                            EHAnimationEventBinder.FindReceivers(Components, Probe, Receivers, out string ReceiverProblem);
                            if (Receivers.Count == 0) Problem = ReceiverProblem;
                            else if (Receivers.Count > 1)
                            {
                                Report.AppendLine($"  NOTE       {Where}: {Receivers.Count} components have {Method} " +
                                                  $"({string.Join(", ", Receivers.Select(R => R.Component.GetType().Name))}); " +
                                                  "an animation event calls all of them");
                            }
                        }

                        if (Problem != null)
                        {
                            Report.AppendLine($"  PROBLEM    {Where}: {Problem}");
                            Work.CanClear = false;
                            ++Problems;
                            continue;
                        }

                        string LoopNote = Clip.isLooping && !RepeatOnLoop
                            ? "  [NOTE: looping clip, the event now fires every loop]"
                            : "";
                        Report.AppendLine($"  MOVE       {Where}{DescribeArgument(NewEvent)}{FixNote}{LoopNote}");
                        if (!NewEventsByClip.TryGetValue(Clip, out List<AnimationEvent> List))
                        {
                            List = new List<AnimationEvent>();
                            NewEventsByClip.Add(Clip, List);
                        }
                        List.Add(NewEvent);
                        ++Moved;
                    }
                }
            }
        }

        private static AnimationClip FindControllerClip(EHStateMachine StateMachine, string ClipName)
        {
            RuntimeAnimatorController Controller = StateMachine.Editor_AnimationController;
            return Controller ? Controller.animationClips.FirstOrDefault(Clip => Clip && Clip.name == ClipName) : null;
        }

        private static void AddEventsToClip(AnimationClip Clip, List<AnimationEvent> NewEvents, bool Apply, StringBuilder Report)
        {
            List<AnimationEvent> Events = AnimationUtility.GetAnimationEvents(Clip).ToList();
            int Added = 0;
            foreach (AnimationEvent NewEvent in NewEvents)
            {
                // Running the migration twice must not add events twice
                if (Events.Any(Existing => IsSameEvent(Existing, NewEvent))) continue;
                Events.Add(NewEvent);
                ++Added;
            }
            string ClipPath = AssetDatabase.GetAssetPath(Clip);
            Report.AppendLine($"  {ClipPath}: add {Added} events{(Added < NewEvents.Count ? $" ({NewEvents.Count - Added} already there)" : "")}");
            if (!Apply || Added == 0) return;
            AnimationUtility.SetAnimationEvents(Clip, Events.OrderBy(Event => Event.time).ToArray());
            EditorUtility.SetDirty(Clip);
        }

        private static bool IsSameEvent(AnimationEvent A, AnimationEvent B)
        {
            return A.functionName == B.functionName &&
                   Mathf.RoundToInt(A.time / EHTime.FixedDeltaTime) == Mathf.RoundToInt(B.time / EHTime.FixedDeltaTime) &&
                   A.intParameter == B.intParameter &&
                   A.floatParameter.Equals(B.floatParameter) &&
                   (A.stringParameter ?? "") == (B.stringParameter ?? "") &&
                   A.objectReferenceParameter == B.objectReferenceParameter;
        }

        private static void ClearClipEvents(string PrefabPath)
        {
            GameObject Root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                foreach (EHStateMachine StateMachine in Root.GetComponentsInChildren<EHStateMachine>(true))
                {
                    if (PrefabUtility.IsPartOfPrefabInstance(StateMachine)) continue;
                    StateMachine.Editor_ClipEvents = Array.Empty<EHAnimClipEvent>();
                }
                PrefabUtility.SaveAsPrefabAsset(Root, PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(Root);
            }
        }

        private static string DescribeArgument(AnimationEvent Event)
        {
            if (Event.objectReferenceParameter) return $"({Event.objectReferenceParameter.name})";
            if (!string.IsNullOrEmpty(Event.stringParameter)) return $"(\"{Event.stringParameter}\")";
            if (Event.intParameter != 0) return $"({Event.intParameter})";
            if (Event.floatParameter != 0) return $"({Event.floatParameter})";
            return "()";
        }
    }
}
