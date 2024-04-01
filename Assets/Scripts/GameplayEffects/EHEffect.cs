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

[Serializable]
public class EHEffect : ScriptableObject
{
    protected EHEffectManagerComponent EffectManagerComponent;
    // Serialize
    public bool ReadyToRemove => readyToRemove;
    protected bool readyToRemove;

    public EEffectType EffectType { get; protected set; } = EEffectType.Default;
    public EStackType StackType { get; protected set; } = EStackType.SingleCount;
    public EEffectDuration DurationType { get; protected set; } = EEffectDuration.Infinite;
    [SerializeField] protected int DurationFrames;
    protected int FramesPassed;

    public virtual void InitializeEffect(EHEffectManagerComponent EffectManagerComponent)
    {
        this.EffectManagerComponent = EffectManagerComponent;
    }

    public virtual void OnBeginEffect()
    {
        FramesPassed = 0;
    }

    public virtual void OnEndEffect() { }

    public virtual void TickEffect()
    {
        switch (DurationType)
        {
            case EEffectDuration.Duration:
                ++FramesPassed;
                if (FramesPassed >= DurationFrames) 
                    readyToRemove = true;
                break;
        }
    }

    public bool IsEffectSameType(EHEffect Effect)
    {
        return EffectType == Effect.EffectType;
    }

    public void SetDurationFrames(int DurationFrames)
    {
        this.DurationFrames = DurationFrames;
    }
}
