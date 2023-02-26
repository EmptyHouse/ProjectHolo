using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHStackableEffect : EHEffect
{
    public int StackCount { get; private set; }

    public override void InitializeEffect(EHEffectManagerComponent EffectManager)
    {
        base.InitializeEffect(EffectManager);
        StackType = EStackType.Stackable;
    }

    public void IncrementStack(int Count = 1)
    {
        StackCount += Count;
        OnStackCountUpdated();
    }
    
    public void DecrementStack(int Count = 1)
    {
        StackCount -= Count;
        OnStackCountUpdated();
    }

    public void ResetStack()
    {
        StackCount = 0;
        OnStackCountUpdated();
    }

    public virtual void OnStackCountUpdated()
    {
        
    }
}
