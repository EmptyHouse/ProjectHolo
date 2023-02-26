using System;
using UnityEngine;


public enum EEffectType
{
    Default,
    HitFreeze,
    HitStun,
    Combo,
}

public enum EStackType
{
    SingleCount,
    Multiple,
    Stackable,
}

[Serializable]
public class EHEffect : ScriptableObject
{
    

    protected EHEffectManagerComponent EffectManagerComponentComponent;
    // Serialize
    public bool ReadyToRemove => readyToRemove;
    protected bool readyToRemove;

    public bool ShouldReplaceEffect => shouldReplaceEffect;

    protected bool shouldReplaceEffect = false;
    public EEffectType EffectType { get; protected set; } = EEffectType.Default;
    public EStackType StackType { get; protected set; } = EStackType.SingleCount;

    public virtual void InitializeEffect(EHEffectManagerComponent EffectManagerComponentComponent)
    {
        this.EffectManagerComponentComponent = EffectManagerComponentComponent;
    }

    public virtual void OnBeginEffect() { }

    public virtual void OnEndEffect() { }

    public virtual void TickEffect() { }

    public bool IsEffectSameType(EHEffect Effect)
    {
        return this.EffectType == Effect.EffectType;
    }
}
