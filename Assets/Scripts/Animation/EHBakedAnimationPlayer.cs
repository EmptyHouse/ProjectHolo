using System.Collections.Generic;
using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.Animation
{
    /// <summary>
    /// Applies frames of an EHBakedAnimationSet to the objects under an Animator's object, in place of evaluating the
    /// Animator. Like the Animator with Write Defaults on, every channel the controller animates is written on every
    /// apply, and a channel the current clip doesn't animate goes back to its default: its value when this was created.
    /// </summary>
    public class EHBakedAnimationPlayer
    {
        // Marks a sprite channel's default value: use DefaultSprite, which need not be in the set's sprite table
        private const float DefaultSpriteIndex = -2f;

        private struct FChannelTarget
        {
            public bool IsValid;
            public EBakedChannelKind Kind;
            public GameObject TargetObject;
            public Transform TargetTransform;
            public SpriteRenderer TargetRenderer;
            public IEHAnimatedFields TargetFields;
            public int FieldHash;
            public Vector4 DefaultValue;
            public Sprite DefaultSprite;
        }

        private readonly EHBakedAnimationSet Set;
        private readonly FChannelTarget[] Targets;
        private readonly Dictionary<int, int> ClipIndexByStateHash = new Dictionary<int, int>();
        // [ClipIndex * ChannelCount + Channel]: index into Set.ClipChannels, or -1 when the clip doesn't animate it
        private readonly int[] ClipChannelLookup;
        private readonly HashSet<int> ReportedMissingStates = new HashSet<int>();

        public int ChannelCount => Targets.Length;

        public EHBakedAnimationPlayer(EHBakedAnimationSet Set, Transform Root)
        {
            this.Set = Set;
            int ChannelCount = Set.Channels.Length;
            Targets = new FChannelTarget[ChannelCount];
            for (int i = 0; i < ChannelCount; ++i)
            {
                Targets[i] = ResolveChannel(Set.Channels[i], Root);
            }

            ClipChannelLookup = new int[Set.Clips.Length * ChannelCount];
            for (int i = 0; i < ClipChannelLookup.Length; ++i) ClipChannelLookup[i] = -1;
            for (int ClipIndex = 0; ClipIndex < Set.Clips.Length; ++ClipIndex)
            {
                FBakedClip Clip = Set.Clips[ClipIndex];
                if (!ClipIndexByStateHash.TryAdd(Clip.StateHash, ClipIndex))
                {
                    Debug.LogWarning($"{Set.name}: two baked states share the hash of '{Clip.StateName}'", Set);
                }
                for (int i = 0; i < Clip.ClipChannelCount; ++i)
                {
                    int ClipChannelIndex = Clip.FirstClipChannel + i;
                    ClipChannelLookup[ClipIndex * ChannelCount + Set.ClipChannels[ClipChannelIndex].Channel] = ClipChannelIndex;
                }
            }
        }

        public bool HasState(int StateHash)
        {
            return ClipIndexByStateHash.ContainsKey(StateHash);
        }

        /// <summary>
        /// Writes every channel at this frame of the state's clip. Frame is frames since the clip started, as EHClipData
        /// counts them: looping clips wrap and the others hold their last frame.
        /// </summary>
        public void ApplyFrame(int StateHash, int Frame)
        {
            if (!ClipIndexByStateHash.TryGetValue(StateHash, out int ClipIndex))
            {
                // The Animator also keeps its current pose when asked to play a state it doesn't have
                if (ReportedMissingStates.Add(StateHash))
                {
                    Debug.LogWarning($"{Set.name}: no baked state with hash {StateHash}. Rebake the animation set", Set);
                }
                return;
            }

            int SampleFrame = EHBakedAnimationSet.GetSampleFrame(Set.Clips[ClipIndex], Frame);
            for (int Channel = 0; Channel < Targets.Length; ++Channel)
            {
                if (!Targets[Channel].IsValid) continue;
                WriteChannel(ref Targets[Channel], GetChannelValue(ClipIndex, SampleFrame, Channel));
            }
        }

        /// <summary>
        /// The value of a channel at a sample frame of a clip: its keys where the clip animates it, its default elsewhere
        /// </summary>
        private Vector4 GetChannelValue(int ClipIndex, int SampleFrame, int Channel)
        {
            Vector4 Value = Targets[Channel].DefaultValue;
            int ClipChannelIndex = ClipChannelLookup[ClipIndex * Targets.Length + Channel];
            if (ClipChannelIndex < 0) return Value;
            FBakedClipChannel ClipChannel = Set.ClipChannels[ClipChannelIndex];
            Vector4 KeyValue = FindKeyValue(ClipChannel, SampleFrame);
            byte Mask = ClipChannel.ComponentMask;
            if ((Mask & 1) != 0) Value.x = KeyValue.x;
            if ((Mask & 2) != 0) Value.y = KeyValue.y;
            if ((Mask & 4) != 0) Value.z = KeyValue.z;
            if ((Mask & 8) != 0) Value.w = KeyValue.w;
            return Value;
        }

        private Vector4 FindKeyValue(in FBakedClipChannel ClipChannel, int SampleFrame)
        {
            // The last key at or before SampleFrame. The bake always writes a key at frame 0
            int Low = ClipChannel.FirstKey;
            int High = ClipChannel.FirstKey + ClipChannel.KeyCount - 1;
            FBakedKey[] Keys = Set.Keys;
            while (Low < High)
            {
                int Mid = (Low + High + 1) >> 1;
                if (Keys[Mid].Frame <= SampleFrame) Low = Mid;
                else High = Mid - 1;
            }
            return Keys[Low].Value;
        }

        private void WriteChannel(ref FChannelTarget Target, Vector4 Value)
        {
            switch (Target.Kind)
            {
                case EBakedChannelKind.GameObjectActive:
                    bool IsActive = Value.x > 0.5f;
                    if (Target.TargetObject.activeSelf != IsActive) Target.TargetObject.SetActive(IsActive);
                    break;
                case EBakedChannelKind.LocalPosition:
                    Target.TargetTransform.localPosition = Value;
                    break;
                case EBakedChannelKind.LocalScale:
                    Target.TargetTransform.localScale = Value;
                    break;
                case EBakedChannelKind.LocalEulerAngles:
                    Target.TargetTransform.localEulerAngles = Value;
                    break;
                case EBakedChannelKind.Sprite:
                    Target.TargetRenderer.sprite = GetSprite(ref Target, Value.x);
                    break;
                case EBakedChannelKind.SortingOrder:
                    Target.TargetRenderer.sortingOrder = Mathf.RoundToInt(Value.x);
                    break;
                case EBakedChannelKind.SpriteColor:
                    Target.TargetRenderer.color = Value;
                    break;
                case EBakedChannelKind.SpriteFlipX:
                    Target.TargetRenderer.flipX = Value.x > 0.5f;
                    break;
                case EBakedChannelKind.SpriteSize:
                    Target.TargetRenderer.size = Value;
                    break;
                case EBakedChannelKind.ScriptField:
                    Target.TargetFields.SetAnimatedField(Target.FieldHash, Value.x);
                    break;
            }
        }

        private Sprite GetSprite(ref FChannelTarget Target, float SpriteIndex)
        {
            if (SpriteIndex == DefaultSpriteIndex) return Target.DefaultSprite;
            int Index = (int)SpriteIndex;
            return Index >= 0 && Index < Set.Sprites.Length ? Set.Sprites[Index] : null;
        }

        private static Vector4 ReadChannel(in FChannelTarget Target)
        {
            switch (Target.Kind)
            {
                case EBakedChannelKind.GameObjectActive: return new Vector4(Target.TargetObject.activeSelf ? 1f : 0f, 0, 0, 0);
                case EBakedChannelKind.LocalPosition: return Target.TargetTransform.localPosition;
                case EBakedChannelKind.LocalScale: return Target.TargetTransform.localScale;
                case EBakedChannelKind.LocalEulerAngles: return Target.TargetTransform.localEulerAngles;
                case EBakedChannelKind.Sprite:
                    Sprite CurrentSprite = Target.TargetRenderer.sprite;
                    return new Vector4(CurrentSprite ? CurrentSprite.GetInstanceID() : 0, 0, 0, 0);
                case EBakedChannelKind.SortingOrder: return new Vector4(Target.TargetRenderer.sortingOrder, 0, 0, 0);
                case EBakedChannelKind.SpriteColor: return Target.TargetRenderer.color;
                case EBakedChannelKind.SpriteFlipX: return new Vector4(Target.TargetRenderer.flipX ? 1f : 0f, 0, 0, 0);
                case EBakedChannelKind.SpriteSize: return Target.TargetRenderer.size;
                case EBakedChannelKind.ScriptField:
                    Target.TargetFields.TryGetAnimatedField(Target.FieldHash, out float FieldValue);
                    return new Vector4(FieldValue, 0, 0, 0);
            }
            return Vector4.zero;
        }

        private FChannelTarget ResolveChannel(in FBakedChannel Channel, Transform Root)
        {
            FChannelTarget Target = new FChannelTarget { Kind = Channel.Kind };
            Transform TargetTransform = string.IsNullOrEmpty(Channel.Path) ? Root : Root.Find(Channel.Path);
            if (!TargetTransform)
            {
                // The Animator skips bindings whose object is missing too
                Debug.LogWarning($"{Set.name}: '{Root.name}' has no object at '{Channel.Path}' ({Channel.Kind})", Root);
                return Target;
            }

            Target.TargetObject = TargetTransform.gameObject;
            Target.TargetTransform = TargetTransform;
            switch (Channel.Kind)
            {
                case EBakedChannelKind.Sprite:
                case EBakedChannelKind.SortingOrder:
                case EBakedChannelKind.SpriteColor:
                case EBakedChannelKind.SpriteFlipX:
                case EBakedChannelKind.SpriteSize:
                    Target.TargetRenderer = TargetTransform.GetComponent<SpriteRenderer>();
                    if (!Target.TargetRenderer)
                    {
                        Debug.LogWarning($"{Set.name}: '{Channel.Path}' has no SpriteRenderer for {Channel.Kind}", Root);
                        return Target;
                    }
                    break;
                case EBakedChannelKind.ScriptField:
                    Target.FieldHash = Animator.StringToHash(Channel.FieldName);
                    foreach (IEHAnimatedFields Fields in TargetTransform.GetComponents<IEHAnimatedFields>())
                    {
                        if (IsTypeOrSubclass(Fields.GetType(), Channel.ComponentType))
                        {
                            Target.TargetFields = Fields;
                            break;
                        }
                    }
                    if (Target.TargetFields == null || !Target.TargetFields.TryGetAnimatedField(Target.FieldHash, out _))
                    {
                        Debug.LogError($"{Set.name}: {Channel.ComponentType}.{Channel.FieldName} on '{Channel.Path}' is animated " +
                                       $"but not handled by its IEHAnimatedFields implementation", Root);
                        return Target;
                    }
                    break;
            }

            Target.IsValid = true;
            Target.DefaultValue = ReadChannel(Target);
            if (Channel.Kind == EBakedChannelKind.Sprite)
            {
                Target.DefaultSprite = Target.TargetRenderer.sprite;
                Target.DefaultValue = new Vector4(DefaultSpriteIndex, 0, 0, 0);
            }
            return Target;
        }

        /// <summary>
        /// ComponentType is the class that declares the field, so a subclass of it (EHKiaraDamageComponent) also matches
        /// </summary>
        private static bool IsTypeOrSubclass(System.Type Type, string TypeName)
        {
            for (; Type != null; Type = Type.BaseType)
            {
                if (Type.FullName == TypeName) return true;
            }
            return false;
        }

#if UNITY_EDITOR
        /// <summary>
        /// The normalized time to evaluate the Animator at for a frame of a state, for validation. Looping clips use the
        /// wrapped frame, as the bake does: the Animator wraps unwrapped time with float rounding that moves keys by a
        /// frame on some loops, and every baked loop is the same as the first
        /// </summary>
        public bool Editor_TryGetValidationTime(int StateHash, int Frame, out float NormalizedTime)
        {
            NormalizedTime = 0f;
            if (!ClipIndexByStateHash.TryGetValue(StateHash, out int ClipIndex)) return false;
            FBakedClip Clip = Set.Clips[ClipIndex];
            if (Clip.FrameCount <= 0) return true;
            NormalizedTime = (float)EHBakedAnimationSet.GetSampleFrame(Clip, Frame) / Clip.FrameCount;
            if (!Clip.IsLooping) NormalizedTime = (float)Frame / Clip.FrameCount;
            return true;
        }

        /// <summary>
        /// What ApplyFrame would write, without writing it, in the form Editor_ReadCurrentValues reads it back. Validation
        /// compares this with what the Animator wrote, so it has no side effects on the game
        /// </summary>
        public void Editor_EvaluateFrame(int StateHash, int Frame, Vector4[] Values)
        {
            if (!ClipIndexByStateHash.TryGetValue(StateHash, out int ClipIndex))
            {
                Editor_ReadCurrentValues(Values);
                return;
            }
            int SampleFrame = EHBakedAnimationSet.GetSampleFrame(Set.Clips[ClipIndex], Frame);
            for (int Channel = 0; Channel < Targets.Length; ++Channel)
            {
                if (!Targets[Channel].IsValid)
                {
                    Values[Channel] = Vector4.zero;
                    continue;
                }
                Vector4 Value = GetChannelValue(ClipIndex, SampleFrame, Channel);
                switch (Targets[Channel].Kind)
                {
                    case EBakedChannelKind.GameObjectActive:
                    case EBakedChannelKind.SpriteFlipX:
                        Value = new Vector4(Value.x > 0.5f ? 1f : 0f, 0, 0, 0);
                        break;
                    case EBakedChannelKind.Sprite:
                        Sprite BakedSprite = GetSprite(ref Targets[Channel], Value.x);
                        Value = new Vector4(BakedSprite ? BakedSprite.GetInstanceID() : 0, 0, 0, 0);
                        break;
                    case EBakedChannelKind.SortingOrder:
                        Value = new Vector4(Mathf.RoundToInt(Value.x), 0, 0, 0);
                        break;
                    case EBakedChannelKind.LocalEulerAngles:
                        // Transform reads Euler angles back in [0, 360)
                        Value = new Vector4(Mathf.Repeat(Value.x, 360f), Mathf.Repeat(Value.y, 360f), Mathf.Repeat(Value.z, 360f), 0);
                        break;
                }
                Values[Channel] = Value;
            }
        }

        /// <summary>
        /// The current value of every channel, read back from its target. Sprites are read as instance ids
        /// </summary>
        public void Editor_ReadCurrentValues(Vector4[] Values)
        {
            for (int i = 0; i < Targets.Length; ++i)
            {
                Values[i] = Targets[i].IsValid ? ReadChannel(Targets[i]) : Vector4.zero;
            }
        }

        /// <summary>
        /// Compares two readings of Editor_ReadCurrentValues and logs the channels that differ
        /// </summary>
        /// <returns>The number of channels that differ</returns>
        public int Editor_CompareValues(Vector4[] Expected, Vector4[] Actual, string Context, int MaxLogs)
        {
            int Mismatches = 0;
            for (int i = 0; i < Targets.Length; ++i)
            {
                if (!Targets[i].IsValid) continue;
                byte Mask = Set.Channels[i].ComponentMask;
                if (Targets[i].Kind == EBakedChannelKind.Sprite || Targets[i].Kind == EBakedChannelKind.GameObjectActive ||
                    Targets[i].Kind == EBakedChannelKind.SpriteFlipX)
                {
                    Mask = 1;
                }
                bool Matches = true;
                for (int Component = 0; Component < 4; ++Component)
                {
                    if ((Mask & (1 << Component)) == 0) continue;
                    if (Mathf.Abs(Expected[i][Component] - Actual[i][Component]) > 1e-3f) Matches = false;
                }
                if (Matches) continue;
                if (Mismatches < MaxLogs)
                {
                    FBakedChannel Channel = Set.Channels[i];
                    string Property = Channel.Kind == EBakedChannelKind.ScriptField ? $"{Channel.ComponentType}.{Channel.FieldName}" : Channel.Kind.ToString();
                    Debug.LogWarning($"Baked animation mismatch {Context}: '{Channel.Path}' {Property} Animator={Expected[i]} baked={Actual[i]}");
                }
                ++Mismatches;
            }
            return Mismatches;
        }
#endif
    }
}
