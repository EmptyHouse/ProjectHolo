using System;
using UnityEngine;

using EmptyHouseGames.ProjectHolo.CharacterComponent;
using EmptyHouseGames.ProjectHolo.Managers;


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
    public class EHEffect : ScriptableObject, ISerializable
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
    
        #region override functions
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