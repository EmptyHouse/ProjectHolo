using System;
using UnityEngine;

[Serializable]
public class EHEffect : ScriptableObject
{
    protected EHEffectManagerComponent EffectManagerComponentComponent;
    // Serialize
    public bool ReadyToRemove => readyToRemove;
    protected bool readyToRemove;

    public virtual void InitializeEffect(EHEffectManagerComponent EffectManagerComponentComponent)
    {
        this.EffectManagerComponentComponent = EffectManagerComponentComponent;
    }

    public virtual void OnBeginEffect() { }

    public virtual void OnEndEffect() { }

    public virtual void TickEffect() { }
}
