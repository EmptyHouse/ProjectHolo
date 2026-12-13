using System;
using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.Animation
{
    /// <summary>
    /// What a baked channel writes to. Each channel is one property on one object under the Animator, with up to four
    /// components (x, y, z, w)
    /// </summary>
    public enum EBakedChannelKind : byte
    {
        GameObjectActive = 0,
        LocalPosition = 1,
        LocalScale = 2,
        LocalEulerAngles = 3,
        Sprite = 4,
        SortingOrder = 5,
        SpriteColor = 6,
        SpriteFlipX = 7,
        SpriteSize = 8,
        // A gameplay field on a component that implements IEHAnimatedFields
        ScriptField = 9,
    }

    [Serializable]
    public struct FBakedChannel
    {
        [Tooltip("Path of the target object, relative to the Animator's object. Empty for the Animator's own object")]
        public string Path;
        public EBakedChannelKind Kind;
        [Tooltip("ScriptField only: full type name of the component")]
        public string ComponentType;
        [Tooltip("ScriptField only: the animated field, as the clip names it (for example ColliderSize.Y)")]
        public string FieldName;
        // Bits 0..3: which of x, y, z, w any clip of the controller animates. Only these are ever written
        public byte ComponentMask;
    }

    /// <summary>
    /// The keys of one channel in one clip: Keys[FirstKey .. FirstKey + KeyCount), sorted by frame. Only frames where the
    /// value changes have a key
    /// </summary>
    [Serializable]
    public struct FBakedClipChannel
    {
        public int Channel;
        public int FirstKey;
        public int KeyCount;
        // Which of x, y, z, w this clip animates. The rest use the channel's default, like Write Defaults does
        public byte ComponentMask;
    }

    [Serializable]
    public struct FBakedKey
    {
        public int Frame;
        // Sprite channels: index into EHBakedAnimationSet.Sprites in x, -1 for no sprite
        public Vector4 Value;
    }

    [Serializable]
    public struct FBakedClip
    {
        public string StateName;
        // Animator.StringToHash of the state name: the hash EHClipData passes to the state machine
        public int StateHash;
        // Clip length in game frames, the same value EHClipData uses (round(length / FixedDeltaTime))
        public int FrameCount;
        public bool IsLooping;
        public int FirstClipChannel;
        public int ClipChannelCount;
        // This clip's animation events: Events[FirstEvent .. FirstEvent + EventCount), sorted by frame
        public int FirstEvent;
        public int EventCount;
    }

    /// <summary>
    /// One animation event of a clip, authored as a Unity animation event in the Animation window and baked to a game
    /// frame. EHStateMachine calls it on every component of the actor that has the method, like Unity would, but inside
    /// the game tick. Unity never fires these itself: the Animator isn't played
    /// </summary>
    [Serializable]
    public struct FBakedEvent
    {
        // Frames since the clip started. For looping clips, the frame within each loop
        public int Frame;
        // Looping clips fire the event on every loop, like Unity animation events do
        public bool RepeatOnLoop;
        public string FunctionName;
        public int IntParameter;
        public float FloatParameter;
        public string StringParameter;
        public UnityEngine.Object ObjectParameter;
    }

    /// <summary>
    /// The clips of one Animator Controller, sampled once per game frame by the editor bake
    /// (ProjectHolo > Animation > Bake All Animation Sets). EHStateMachine applies a frame from this instead of
    /// evaluating the Unity Animator. See Docs/RollbackStateSaving.md section 8.
    /// </summary>
    public class EHBakedAnimationSet : ScriptableObject
    {
        [Tooltip("The controller this was baked from")]
        public RuntimeAnimatorController SourceController;
        public FBakedChannel[] Channels = Array.Empty<FBakedChannel>();
        public FBakedClip[] Clips = Array.Empty<FBakedClip>();
        public FBakedClipChannel[] ClipChannels = Array.Empty<FBakedClipChannel>();
        public FBakedKey[] Keys = Array.Empty<FBakedKey>();
        public Sprite[] Sprites = Array.Empty<Sprite>();
        public FBakedEvent[] Events = Array.Empty<FBakedEvent>();

        /// <summary>
        /// The sample index for a frame of a clip, the way the Animator maps normalized time: looping clips wrap,
        /// the others hold their last frame
        /// </summary>
        public static int GetSampleFrame(in FBakedClip Clip, int Frame)
        {
            if (Clip.FrameCount <= 0 || Frame <= 0) return 0;
            if (Clip.IsLooping) return Frame % Clip.FrameCount;
            return Frame < Clip.FrameCount ? Frame : Clip.FrameCount;
        }
    }
}
