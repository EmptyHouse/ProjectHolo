using System;
using UnityEngine;

[Serializable]
public class EHEffect : ScriptableObject
{
    protected enum EEffectType
    {
        Default,
        HitFreeze,
        HitStun,
    }

    protected EHEffectManagerComponent EffectManagerComponentComponent;
    // Serialize
    public bool ReadyToRemove => readyToRemove;
    protected bool readyToRemove;

    public bool ShouldReplaceEffect => shouldReplaceEffect;

    protected bool shouldReplaceEffect = false;
    protected EEffectType EffectType = EEffectType.Default;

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
