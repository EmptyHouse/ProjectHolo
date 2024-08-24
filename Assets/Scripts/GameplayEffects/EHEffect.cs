using System;
using UnityEngine;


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

public class EHEffectSaveState : EHStateHolder
{
    public bool ReadyToRemove;
    public int FramesPassed;
}

[Serializable]
public class EHEffect : ScriptableObject, ISerializable
{
    public EHEffectSaveState EffectSaveState;
    protected EHEffectManagerComponent EffectManagerComponent;
    public EEffectType EffectType { get; protected set; } = EEffectType.Default;
    public EStackType StackType { get; protected set; } = EStackType.SingleCount;
    public EEffectDuration DurationType { get; protected set; } = EEffectDuration.Infinite;
    [SerializeField] protected int DurationFrames;

    // Serialize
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

    protected EHEffectSaveState CreateNewEffectSaveState() => new EHEffectSaveState();

    public virtual void InitializeEffect(EHEffectManagerComponent EffectManagerComponent)
    {
        EffectSaveState = CreateNewEffectSaveState();
        this.EffectManagerComponent = EffectManagerComponent;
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
                if (r_FramesPassed >= DurationFrames) 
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
        this.DurationFrames = DurationFrames;
    }
    
    #region override functions
    public EHStateHolder SaveStateHolder()
    {
        return EffectSaveState;
    }

    public virtual void LoadStateHolder(EHStateHolder ReloadState)
    {
        EHEffectSaveState ReloadEffectSaveState = (EHEffectSaveState) ReloadState;
        EffectSaveState = ReloadEffectSaveState;
    }
    #endregion
}
