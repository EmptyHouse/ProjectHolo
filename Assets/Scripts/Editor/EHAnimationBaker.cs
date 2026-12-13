using System;
using System.Collections.Generic;
using System.IO;
using EmptyHouseGames.ProjectHolo.Animation;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.EditorTools
{
    /// <summary>
    /// Bakes the clips of an Animator Controller into an EHBakedAnimationSet: every property any clip animates, sampled
    /// once per game frame, stored as step keys. See Docs/RollbackStateSaving.md section 8.
    /// </summary>
    public static class EHAnimationBaker
    {
        private const string MenuRoot = "ProjectHolo/Animation/";
        private const string BakedSuffix = "_Baked.asset";

        [MenuItem(MenuRoot + "Bake All Animation Sets")]
        public static void BakeAll()
        {
            var BakedControllers = new Dictionary<AnimatorController, EHBakedAnimationSet>();

            // Every prefab state machine gets its controller baked and the set assigned
            foreach (string Guid in AssetDatabase.FindAssets("t:Prefab"))
            {
                string PrefabPath = AssetDatabase.GUIDToAssetPath(Guid);
                GameObject Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
                if (!Prefab) continue;
                bool PrefabChanged = false;
                foreach (EHStateMachine StateMachine in Prefab.GetComponentsInChildren<EHStateMachine>(true))
                {
                    AnimatorController Controller = StateMachine.Editor_AnimationController as AnimatorController;
                    if (!Controller)
                    {
                        Debug.LogError($"Baked animation: {PrefabPath} ({StateMachine.name}) has no Animation Controller assigned on its " +
                                       "EHStateMachine", Prefab);
                        continue;
                    }
                    if (!BakedControllers.TryGetValue(Controller, out EHBakedAnimationSet Set))
                    {
                        Set = BakeController(Controller);
                        BakedControllers.Add(Controller, Set);
                    }
                        ValidateEventReceivers(Set, StateMachine, PrefabPath);
                    if (StateMachine.Editor_BakedAnimations != Set)
                    {
                        StateMachine.Editor_BakedAnimations = Set;
                        EditorUtility.SetDirty(StateMachine);
                        PrefabChanged = true;
                    }
                }
                if (PrefabChanged)
                {
                    PrefabUtility.SavePrefabAsset(Prefab);
                    Debug.Log($"Baked animation: assigned the baked set in {PrefabPath}", Prefab);
                }
            }

            // Sets that no prefab uses at the moment are kept up to date too
            foreach (EHBakedAnimationSet Set in FindAllSets())
            {
                if (Set.SourceController is AnimatorController Controller && !BakedControllers.ContainsKey(Controller))
                {
                    BakedControllers.Add(Controller, BakeController(Controller));
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"Baked animation: baked {BakedControllers.Count} animation set(s)");
        }

        [MenuItem("Assets/ProjectHolo/Bake Animation Set")]
        private static void BakeSelectedControllers()
        {
            foreach (UnityEngine.Object Selected in Selection.objects)
            {
                if (Selected is AnimatorController Controller) BakeController(Controller);
            }
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Assets/ProjectHolo/Bake Animation Set", true)]
        private static bool CanBakeSelectedControllers()
        {
            foreach (UnityEngine.Object Selected in Selection.objects)
            {
                if (Selected is AnimatorController) return true;
            }
            return false;
        }

        public static IEnumerable<EHBakedAnimationSet> FindAllSets()
        {
            foreach (string Guid in AssetDatabase.FindAssets("t:" + nameof(EHBakedAnimationSet)))
            {
                EHBakedAnimationSet Set = AssetDatabase.LoadAssetAtPath<EHBakedAnimationSet>(AssetDatabase.GUIDToAssetPath(Guid));
                if (Set) yield return Set;
            }
        }

        public static string GetBakedSetPath(AnimatorController Controller)
        {
            string ControllerPath = AssetDatabase.GetAssetPath(Controller);
            return Path.Combine(Path.GetDirectoryName(ControllerPath) ?? "", Path.GetFileNameWithoutExtension(ControllerPath) + BakedSuffix)
                .Replace('\\', '/');
        }

        #region bake
        private struct FChannelKey : IComparable<FChannelKey>
        {
            public string Path;
            public EBakedChannelKind Kind;
            public string ComponentType;
            public string FieldName;

            public int CompareTo(FChannelKey Other)
            {
                int Result = string.CompareOrdinal(Path, Other.Path);
                if (Result != 0) return Result;
                Result = Kind.CompareTo(Other.Kind);
                if (Result != 0) return Result;
                Result = string.CompareOrdinal(ComponentType, Other.ComponentType);
                if (Result != 0) return Result;
                return string.CompareOrdinal(FieldName, Other.FieldName);
            }
        }

        /// <summary>
        /// One curve binding of a clip, mapped onto a channel component
        /// </summary>
        private struct FMappedBinding
        {
            public FChannelKey Key;
            public int Component;
            public EditorCurveBinding Binding;
            public bool IsObjectReference;
        }

        /// <summary>
        /// Bakes the controller into its set next to it (Name_Baked.asset), creating it the first time
        /// </summary>
        public static EHBakedAnimationSet BakeController(AnimatorController Controller)
        {
            string SetPath = GetBakedSetPath(Controller);
            EHBakedAnimationSet Set = AssetDatabase.LoadAssetAtPath<EHBakedAnimationSet>(SetPath);
            bool IsNewSet = !Set;
            if (IsNewSet) Set = ScriptableObject.CreateInstance<EHBakedAnimationSet>();

            BakeInto(Controller, Set);

            if (IsNewSet) AssetDatabase.CreateAsset(Set, SetPath);
            else EditorUtility.SetDirty(Set);
            Debug.Log($"Baked animation: {Controller.name} -> {SetPath} ({Set.Clips.Length} states, {Set.Channels.Length} channels, " +
                      $"{Set.Keys.Length} keys)", Set);
            return Set;
        }

        private static void BakeInto(AnimatorController Controller, EHBakedAnimationSet Set)
        {
            if (Controller.layers.Length > 1)
            {
                Debug.LogError($"Baked animation: {Controller.name} has {Controller.layers.Length} layers. Only the base layer is baked", Controller);
            }

            // 1. Channels: every property any clip of the controller animates, which is what the Animator binds
            var MappedBindingsByClip = new Dictionary<AnimationClip, List<FMappedBinding>>();
            var ChannelMasks = new SortedDictionary<FChannelKey, byte>();
            foreach (AnimationClip Clip in Controller.animationClips)
            {
                if (!Clip || MappedBindingsByClip.ContainsKey(Clip)) continue;
                List<FMappedBinding> Mapped = MapClipBindings(Clip);
                MappedBindingsByClip.Add(Clip, Mapped);
                foreach (FMappedBinding Binding in Mapped)
                {
                    ChannelMasks.TryGetValue(Binding.Key, out byte Mask);
                    ChannelMasks[Binding.Key] = (byte)(Mask | (1 << Binding.Component));
                }
            }

            var Channels = new List<FBakedChannel>();
            var ChannelIndices = new Dictionary<FChannelKey, int>();
            foreach (KeyValuePair<FChannelKey, byte> Channel in ChannelMasks)
            {
                ChannelIndices.Add(Channel.Key, Channels.Count);
                Channels.Add(new FBakedChannel
                {
                    Path = Channel.Key.Path,
                    Kind = Channel.Key.Kind,
                    ComponentType = Channel.Key.ComponentType ?? "",
                    FieldName = Channel.Key.FieldName ?? "",
                    ComponentMask = Channel.Value,
                });
            }

            // 2. States, 3. frames, 5. step keys
            var Clips = new List<FBakedClip>();
            var ClipChannels = new List<FBakedClipChannel>();
            var Keys = new List<FBakedKey>();
            var Sprites = new List<Sprite>();
            var SpriteIndices = new Dictionary<Sprite, int>();
            var Events = new List<FBakedEvent>();
            foreach (AnimatorState State in CollectStates(Controller.layers[0].stateMachine))
            {
                if (State.motion is BlendTree)
                {
                    Debug.LogError($"Baked animation: {Controller.name} state {State.name} uses a blend tree, which isn't supported", Controller);
                    continue;
                }
                AnimationClip Clip = State.motion as AnimationClip;
                if (!Clip)
                {
                    // An empty state: like the Animator, it writes only defaults
                    Clips.Add(new FBakedClip { StateName = State.name, StateHash = Animator.StringToHash(State.name) });
                    continue;
                }
                if (State.speed != 1f || State.cycleOffset != 0f || State.mirror)
                {
                    Debug.LogError($"Baked animation: {Controller.name} state {State.name} uses speed, cycle offset or mirror, which are not baked", Controller);
                }
                if (State.name != Clip.name)
                {
                    // EHClipData asks for the state named after the clip, so this state can never be played
                    Debug.LogWarning($"Baked animation: {Controller.name} state '{State.name}' plays clip '{Clip.name}'. " +
                                     $"States are played by their clip's name, so rename the state to '{Clip.name}'", Controller);
                }

                int FrameCount = Mathf.RoundToInt(Clip.length / EHTime.FixedDeltaTime);
                FBakedClip BakedClip = new FBakedClip
                {
                    StateName = State.name,
                    StateHash = Animator.StringToHash(State.name),
                    FrameCount = FrameCount,
                    IsLooping = Clip.isLooping,
                    FirstClipChannel = ClipChannels.Count,
                };

                // Group this clip's bindings by channel
                var BindingsByChannel = new SortedDictionary<FChannelKey, List<FMappedBinding>>();
                foreach (FMappedBinding Binding in MappedBindingsByClip[Clip])
                {
                    if (!BindingsByChannel.TryGetValue(Binding.Key, out List<FMappedBinding> List))
                    {
                        List = new List<FMappedBinding>();
                        BindingsByChannel.Add(Binding.Key, List);
                    }
                    List.Add(Binding);
                }

                foreach (KeyValuePair<FChannelKey, List<FMappedBinding>> Channel in BindingsByChannel)
                {
                    FBakedClipChannel ClipChannel = new FBakedClipChannel
                    {
                        Channel = ChannelIndices[Channel.Key],
                        FirstKey = Keys.Count,
                    };
                    var Curves = new AnimationCurve[4];
                    // Int and enum fields are stored as discrete curves: each value is the int's bits reinterpreted as a
                    // float (2 is stored as 3e-45). The Animator writes the int, so decode it the same way
                    var IsDiscrete = new bool[4];
                    ObjectReferenceKeyframe[] SpriteKeys = null;
                    foreach (FMappedBinding Binding in Channel.Value)
                    {
                        // Unity can list one property under two names (localEulerAngles and localEulerAnglesRaw): the first wins
                        if ((ClipChannel.ComponentMask & (1 << Binding.Component)) != 0) continue;
                        ClipChannel.ComponentMask |= (byte)(1 << Binding.Component);
                        if (Binding.IsObjectReference) SpriteKeys = AnimationUtility.GetObjectReferenceCurve(Clip, Binding.Binding);
                        else Curves[Binding.Component] = AnimationUtility.GetEditorCurve(Clip, Binding.Binding);
                        IsDiscrete[Binding.Component] = Binding.Binding.isDiscreteCurve;
                    }

                    bool HasPrevious = false;
                    Vector4 Previous = default;
                    for (int Frame = 0; Frame <= FrameCount; ++Frame)
                    {
                        // The time the Animator samples for this frame: EHClipData's normalized time times the length, in
                        // float, exactly as the Animator gets it. No snapping to keys: float rounding often puts this a hair
                        // before a key authored on this frame, and the Animator then still shows the previous value, so
                        // the baked data must too
                        float NormalizedTime = FrameCount > 0 ? (float)Frame / FrameCount : 0f;
                        float SampleTime = NormalizedTime * Clip.length;
                        Vector4 Value = Vector4.zero;
                        if (Channel.Key.Kind == EBakedChannelKind.Sprite)
                        {
                            Value.x = GetSpriteIndex(SampleSprite(SpriteKeys, SampleTime), Sprites, SpriteIndices);
                        }
                        else
                        {
                            for (int Component = 0; Component < 4; ++Component)
                            {
                                if (Curves[Component] == null) continue;
                                float CurveValue = EvaluateCurve(Curves[Component], SampleTime);
                                Value[Component] = IsDiscrete[Component] ? BitConverter.SingleToInt32Bits(CurveValue) : CurveValue;
                            }
                        }

                        // Exact compare: Vector4 == is approximate
                        if (HasPrevious && Value.Equals(Previous)) continue;
                        Keys.Add(new FBakedKey { Frame = Frame, Value = Value });
                        Previous = Value;
                        HasPrevious = true;
                    }
                    ClipChannel.KeyCount = Keys.Count - ClipChannel.FirstKey;
                    ClipChannels.Add(ClipChannel);
                }
                BakedClip.ClipChannelCount = ClipChannels.Count - BakedClip.FirstClipChannel;

                BakedClip.FirstEvent = Events.Count;
                BakeEvents(Controller, Clip, FrameCount, Events);
                BakedClip.EventCount = Events.Count - BakedClip.FirstEvent;
                Clips.Add(BakedClip);
            }

            Set.SourceController = Controller;
            Set.Channels = Channels.ToArray();
            Set.Clips = Clips.ToArray();
            Set.ClipChannels = ClipChannels.ToArray();
            Set.Keys = Keys.ToArray();
            Set.Sprites = Sprites.ToArray();
            Set.Events = Events.ToArray();
        }

        /// <summary>
        /// Bakes the clip's Unity animation events to game frames. Reports events that can never fire: past the last frame
        /// a non-looping clip plays. Frame FrameCount itself is played (by states that leave on exit time), so it is valid
        /// </summary>
        private static void BakeEvents(AnimatorController Controller, AnimationClip Clip, int FrameCount, List<FBakedEvent> Events)
        {
            AnimationEvent[] ClipEvents = AnimationUtility.GetAnimationEvents(Clip);
            if (ClipEvents.Length == 0) return;
            int First = Events.Count;
            foreach (AnimationEvent ClipEvent in ClipEvents)
            {
                int Frame = Mathf.RoundToInt(ClipEvent.time / EHTime.FixedDeltaTime);
                string Where = $"{Controller.name} clip {Clip.name}: event {ClipEvent.functionName} at frame {Frame}";
                if (string.IsNullOrEmpty(ClipEvent.functionName))
                {
                    Debug.LogError($"Baked animation: {Controller.name} clip {Clip.name} has an event at frame {Frame} with no function", Clip);
                    continue;
                }
                if (Clip.isLooping)
                {
                    // An event on the last frame of a loop is the first frame of the next one
                    if (FrameCount > 0) Frame %= FrameCount;
                }
                else if (Frame > FrameCount)
                {
                    Debug.LogError($"Baked animation: {Where} can never fire: the clip is {FrameCount} frames, so its last " +
                                   $"frame is {FrameCount}. Move the event onto the clip", Clip);
                }
                Events.Add(new FBakedEvent
                {
                    Frame = Frame,
                    RepeatOnLoop = Clip.isLooping,
                    FunctionName = ClipEvent.functionName,
                    IntParameter = ClipEvent.intParameter,
                    FloatParameter = ClipEvent.floatParameter,
                    StringParameter = ClipEvent.stringParameter ?? "",
                    ObjectParameter = ClipEvent.objectReferenceParameter,
                });
            }
            // Stable sort by frame, so events on one frame keep the clip's order
            List<FBakedEvent> Sorted = Events.GetRange(First, Events.Count - First);
            for (int i = 1; i < Sorted.Count; ++i)
            {
                FBakedEvent Event = Sorted[i];
                int j = i - 1;
                for (; j >= 0 && Sorted[j].Frame > Event.Frame; --j) Sorted[j + 1] = Sorted[j];
                Sorted[j + 1] = Event;
            }
            for (int i = 0; i < Sorted.Count; ++i) Events[First + i] = Sorted[i];
        }

        /// <summary>
        /// Reports baked events that no component of the actor receives, so they would silently do nothing
        /// </summary>
        private static void ValidateEventReceivers(EHBakedAnimationSet Set, EHStateMachine StateMachine, string PrefabPath)
        {
            if (Set.Events.Length == 0) return;
            MonoBehaviour[] Components = StateMachine.GetComponents<MonoBehaviour>();
            var Receivers = new List<EHAnimationEventBinder.FReceiver>();
            var Reported = new HashSet<string>();
            foreach (FBakedClip Clip in Set.Clips)
            {
                for (int e = Clip.FirstEvent; e < Clip.FirstEvent + Clip.EventCount; ++e)
                {
                    FBakedEvent Event = Set.Events[e];
                    EHAnimationEventBinder.FindReceivers(Components, Event, Receivers, out string Problem);
                    if (Receivers.Count > 0 || !Reported.Add($"{Clip.StateName}/{Event.FunctionName}")) continue;
                    Debug.LogError($"Baked animation: {PrefabPath}: event {Event.FunctionName} on clip {Clip.StateName} " +
                                   $"frame {Event.Frame} is not received by any component of {StateMachine.name} ({Problem})",
                        StateMachine);
                }
            }
        }

        private static List<AnimatorState> CollectStates(AnimatorStateMachine StateMachine, List<AnimatorState> States = null)
        {
            States ??= new List<AnimatorState>();
            foreach (ChildAnimatorState Child in StateMachine.states) States.Add(Child.state);
            foreach (ChildAnimatorStateMachine Child in StateMachine.stateMachines) CollectStates(Child.stateMachine, States);
            return States;
        }

        private static float EvaluateCurve(AnimationCurve Curve, float SampleTime)
        {
            return Curve.Evaluate(SampleTime);
        }

        private static Sprite SampleSprite(ObjectReferenceKeyframe[] SpriteKeys, float SampleTime)
        {
            if (SpriteKeys == null || SpriteKeys.Length == 0) return null;
            UnityEngine.Object Result = SpriteKeys[0].value;
            foreach (ObjectReferenceKeyframe Key in SpriteKeys)
            {
                if (Key.time <= SampleTime) Result = Key.value;
                else break;
            }
            return Result as Sprite;
        }

        private static int GetSpriteIndex(Sprite Sprite, List<Sprite> Sprites, Dictionary<Sprite, int> SpriteIndices)
        {
            if (!Sprite) return -1;
            if (!SpriteIndices.TryGetValue(Sprite, out int Index))
            {
                Index = Sprites.Count;
                Sprites.Add(Sprite);
                SpriteIndices.Add(Sprite, Index);
            }
            return Index;
        }

        private static List<FMappedBinding> MapClipBindings(AnimationClip Clip)
        {
            var Mapped = new List<FMappedBinding>();
            foreach (EditorCurveBinding Binding in AnimationUtility.GetCurveBindings(Clip))
            {
                if (TryMapBinding(Binding, false, out FMappedBinding Result)) Mapped.Add(Result);
                else Debug.LogError($"Baked animation: clip {Clip.name} animates {Binding.type?.Name ?? "(missing script)"}.{Binding.propertyName} on '{Binding.path}', which can't be baked", Clip);
            }
            foreach (EditorCurveBinding Binding in AnimationUtility.GetObjectReferenceCurveBindings(Clip))
            {
                if (TryMapBinding(Binding, true, out FMappedBinding Result)) Mapped.Add(Result);
                else Debug.LogError($"Baked animation: clip {Clip.name} animates {Binding.type?.Name ?? "(missing script)"}.{Binding.propertyName} on '{Binding.path}', which can't be baked", Clip);
            }
            return Mapped;
        }

        private static bool TryMapBinding(EditorCurveBinding Binding, bool IsObjectReference, out FMappedBinding Result)
        {
            Result = new FMappedBinding
            {
                Binding = Binding,
                IsObjectReference = IsObjectReference,
                Key = new FChannelKey { Path = Binding.path },
            };
            string Property = Binding.propertyName;

            if (Binding.type == typeof(GameObject) && Property == "m_IsActive")
            {
                Result.Key.Kind = EBakedChannelKind.GameObjectActive;
                return true;
            }

            if (Binding.type == typeof(Transform))
            {
                if (TrySplitComponent(Property, "m_LocalPosition", out Result.Component)) Result.Key.Kind = EBakedChannelKind.LocalPosition;
                else if (TrySplitComponent(Property, "m_LocalScale", out Result.Component)) Result.Key.Kind = EBakedChannelKind.LocalScale;
                else if (TrySplitComponent(Property, "localEulerAnglesRaw", out Result.Component) ||
                         TrySplitComponent(Property, "localEulerAngles", out Result.Component) ||
                         TrySplitComponent(Property, "localEulerAnglesBaked", out Result.Component) ||
                         TrySplitComponent(Property, "m_LocalEulerAngles", out Result.Component))
                {
                    Result.Key.Kind = EBakedChannelKind.LocalEulerAngles;
                }
                else return false;
                return true;
            }

            if (Binding.type == typeof(SpriteRenderer))
            {
                if (Property == "m_Sprite" && IsObjectReference) Result.Key.Kind = EBakedChannelKind.Sprite;
                else if (Property == "m_SortingOrder") Result.Key.Kind = EBakedChannelKind.SortingOrder;
                else if (Property == "m_FlipX") Result.Key.Kind = EBakedChannelKind.SpriteFlipX;
                else if (TrySplitComponent(Property, "m_Color", out Result.Component)) Result.Key.Kind = EBakedChannelKind.SpriteColor;
                else if (TrySplitComponent(Property, "m_Size", out Result.Component)) Result.Key.Kind = EBakedChannelKind.SpriteSize;
                else return false;
                return true;
            }

            if (!IsObjectReference && typeof(MonoBehaviour).IsAssignableFrom(Binding.type))
            {
                if (!typeof(IEHAnimatedFields).IsAssignableFrom(Binding.type)) return false;
                Result.Key.Kind = EBakedChannelKind.ScriptField;
                // Key the channel by the class that declares the field, so clips that bind it through a base class and
                // clips that bind it through a subclass (Kiara's damage component) share one channel
                Result.Key.ComponentType = GetFieldDeclaringType(Binding.type, Property).FullName;
                Result.Key.FieldName = Property;
                return true;
            }
            return false;
        }

        private static Type GetFieldDeclaringType(Type ComponentType, string Property)
        {
            // "ColliderSize.Y" is the Y of the ColliderSize field
            int Dot = Property.IndexOf('.');
            string FieldName = Dot >= 0 ? Property.Substring(0, Dot) : Property;
            for (Type Type = ComponentType; Type != null && Type != typeof(MonoBehaviour); Type = Type.BaseType)
            {
                const System.Reflection.BindingFlags Flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public |
                                                             System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly;
                if (Type.GetField(FieldName, Flags) != null) return Type;
            }
            return ComponentType;
        }

        /// <summary>
        /// Splits "Name.x" into its component index. Accepts x/y/z/w and r/g/b/a
        /// </summary>
        private static bool TrySplitComponent(string Property, string Name, out int Component)
        {
            Component = 0;
            if (Property.Length != Name.Length + 2 || !Property.StartsWith(Name, StringComparison.Ordinal) || Property[Name.Length] != '.')
            {
                return false;
            }
            Component = Property[Name.Length + 1] switch
            {
                'x' or 'r' => 0,
                'y' or 'g' => 1,
                'z' or 'b' => 2,
                'w' or 'a' => 3,
                _ => -1,
            };
            return Component >= 0;
        }
        #endregion bake
    }

    /// <summary>
    /// Rebakes animation sets when one of their clips or controllers changes, so baked data never goes stale
    /// </summary>
    public class EHAnimationBakePostprocessor : AssetPostprocessor
    {
        private static readonly HashSet<string> PendingPaths = new HashSet<string>();

        private static void OnPostprocessAllAssets(string[] ImportedAssets, string[] DeletedAssets, string[] MovedAssets, string[] MovedFromAssetPaths)
        {
            bool AnyAnimationChanged = false;
            foreach (string AssetPath in ImportedAssets)
            {
                if (AssetPath.EndsWith(".anim", StringComparison.OrdinalIgnoreCase) ||
                    AssetPath.EndsWith(".controller", StringComparison.OrdinalIgnoreCase))
                {
                    PendingPaths.Add(AssetPath);
                    AnyAnimationChanged = true;
                }
            }
            // Bake after the import finishes, not inside it
            if (AnyAnimationChanged) EditorApplication.delayCall += RebakeChangedSets;
        }

        private static void RebakeChangedSets()
        {
            EditorApplication.delayCall -= RebakeChangedSets;
            if (PendingPaths.Count == 0) return;
            var ChangedPaths = new HashSet<string>(PendingPaths);
            PendingPaths.Clear();

            bool AnyBaked = false;
            foreach (EHBakedAnimationSet Set in EHAnimationBaker.FindAllSets())
            {
                if (!(Set.SourceController is AnimatorController Controller)) continue;
                bool UsesChangedAsset = ChangedPaths.Contains(AssetDatabase.GetAssetPath(Controller));
                if (!UsesChangedAsset)
                {
                    foreach (AnimationClip Clip in Controller.animationClips)
                    {
                        if (Clip && ChangedPaths.Contains(AssetDatabase.GetAssetPath(Clip)))
                        {
                            UsesChangedAsset = true;
                            break;
                        }
                    }
                }
                if (!UsesChangedAsset) continue;
                EHAnimationBaker.BakeController(Controller);
                AnyBaked = true;
            }
            if (AnyBaked) AssetDatabase.SaveAssets();
        }
    }
}
