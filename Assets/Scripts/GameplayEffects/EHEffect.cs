using System;
using UnityEngine;

using EmptyHouseGames.ProjectHolo.CharacterComponent;
using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.Network;


namespace EmptyHouseGames.ProjectHolo.GameplayEffects
{
    public enum EEffectType
    {
        Default,
        HitFreeze,
        HitStun,
        Knockback,
        Combo,
        Super,
        Dash,
        CameraShake,
    
        // Gura Specific
        GuraTridentHold,
    }

    public enum EStackType
    {
        SingleCount,
        Multiple,
        Stackable,
    }

// TO-DO implement this to function for Instant effects
    public enum EEffectDuration
    {
        Instant,  // Calls BeginEffect, OnEndEffect and is removed from the manager in the same frame  
        Duration, // Will be removed after duration (in frames) is reached
        Infinite, // Must be manually removed
    }

    public class EffectStateHolder : EHStateHolder
    {
        public bool ReadyToRemove;
        public int FramesPassed;
        public EHEffectManagerComponent EffectManagerComponent;
        // Runtime duration. Starts as the asset's DurationFrames and is changed by SetDurationFrames. Effects are
        // pooled and reused, so this must be saved or a rollback keeps a duration set later in the timeline.
        public int DurationFrames;
        // Used by EHStackableEffect (combo count)
        public int StackCount;
    }

    [Serializable]
    public class EHEffect : ScriptableObject, ISerializable, IRollbackState
    {
        /// <summary>
        /// Rollback id, set by EHGameSerializationManager when this is registered (its index in the registration list).
        /// Saved state refers to this object by this id. -1 while not registered.
        /// </summary>
        public int SimId { get; set; } = -1;

        public EffectStateHolder EffectSaveState;

        protected EHEffectManagerComponent r_EffectManagerComponent
        {
            get => EffectSaveState.EffectManagerComponent;
            set => EffectSaveState.EffectManagerComponent = value;
        }
    
        public EEffectType EffectType { get; protected set; } = EEffectType.Default;
        public EStackType StackType { get; protected set; } = EStackType.SingleCount;
        public EEffectDuration DurationType { get; protected set; } = EEffectDuration.Infinite;
        [SerializeField, Tooltip("Default duration. The runtime value is r_DurationFrames")] protected int DurationFrames;

        // Serialize
        protected int r_DurationFrames
        {
            get => EffectSaveState.DurationFrames;
            set => EffectSaveState.DurationFrames = value;
        }
        public bool r_ReadyToRemove
        {
            get => EffectSaveState.ReadyToRemove;
            set => EffectSaveState.ReadyToRemove = value;
        }
        protected int r_FramesPassed
        {
            get => EffectSaveState.FramesPassed;
            set => EffectSaveState.FramesPassed = value;
        }

        protected virtual EffectStateHolder CreateNewEffectSaveState() => new EffectStateHolder();

        protected virtual void Awake()
        {
            EffectSaveState = CreateNewEffectSaveState();
            EffectSaveState.DurationFrames = DurationFrames;
        }


        public virtual void InitializeEffect(EHEffectManagerComponent EffectManagerComponent)
        {
            r_EffectManagerComponent = EffectManagerComponent;
            r_ReadyToRemove = false;
        }

        public virtual void OnBeginEffect()
        {
            r_FramesPassed = 0;
        }

        public virtual void OnEndEffect() { }

        public virtual void TickEffect()
        {
            switch (DurationType)
            {
                case EEffectDuration.Duration:
                    ++r_FramesPassed;
                    if (r_FramesPassed >= r_DurationFrames)
                        r_ReadyToRemove = true;
                    break;
            }
        }

        public bool IsEffectSameType(EHEffect Effect)
        {
            if (Effect.EffectType == EEffectType.Default) return false;
            return EffectType == Effect.EffectType;
        }

        public void SetDurationFrames(int DurationFrames)
        {
            r_DurationFrames = DurationFrames;
        }
    
        #region rollback state
        /// <summary>
        /// True when this effect's state holder is exactly BinaryStateType, so every class in its hierarchy has
        /// WriteStateFields/ReadStateFields. Effects with their own holder type stay on the holder path until migrated.
        /// </summary>
        public bool UsesBinaryState => EffectSaveState != null && EffectSaveState.GetType() == BinaryStateType;

        /// <summary>
        /// The state holder type whose fields WriteStateFields/ReadStateFields write and read
        /// </summary>
        protected virtual Type BinaryStateType => typeof(EffectStateHolder);

        public void WriteState(EHStateWriter Writer) => WriteStateFields(Writer);

        public void ReadState(EHStateReader Reader)
        {
            ReadStateFields(Reader);
            ApplyLoadedState();
        }

        /// <summary>
        /// Write this class's saved fields. Overrides call base first, then write their own fields.
        /// </summary>
        protected virtual void WriteStateFields(EHStateWriter Writer)
        {
            Writer.Write(EffectSaveState.ReadyToRemove, "ReadyToRemove");
            Writer.Write(EffectSaveState.FramesPassed, "FramesPassed");
            // A pooled effect can be applied to either character, so the manager it belongs to is state
            Writer.WriteRef(EffectSaveState.EffectManagerComponent, "EffectManagerComponent");
            Writer.Write(EffectSaveState.DurationFrames, "DurationFrames");
            Writer.Write(EffectSaveState.StackCount, "StackCount");
        }

        /// <summary>
        /// Read the fields written by WriteStateFields, in the same order. Overrides call base first.
        /// </summary>
        protected virtual void ReadStateFields(EHStateReader Reader)
        {
            EffectSaveState.ReadyToRemove = Reader.ReadBool();
            EffectSaveState.FramesPassed = Reader.ReadInt();
            EffectSaveState.EffectManagerComponent = Reader.ReadRef<EHEffectManagerComponent>();
            EffectSaveState.DurationFrames = Reader.ReadInt();
            EffectSaveState.StackCount = Reader.ReadInt();
        }

        /// <summary>
        /// Pushes the loaded state to Unity (sprites, transforms). Runs once every class in the hierarchy has read its
        /// fields. Only used by the binary path.
        /// </summary>
        protected virtual void ApplyLoadedState() { }
        #endregion rollback state

        #region override functions
        // Legacy holder path, used by subclasses that are not migrated yet (see UsesBinaryState)
        public virtual EHStateHolder SaveStateHolder()
        {
            return EffectSaveState;
        }

        public virtual void LoadStateHolder(EHStateHolder ReloadState)
        {
            EffectSaveState = ReloadState as EffectStateHolder;
        }
        #endregion
        protected EHLocalGameMode GetLocalGameMode()
        {
            return EHGameInstance.Instance.GameMode as EHLocalGameMode;
        }
    }
}