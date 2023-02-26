using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHComboEffect : EHStackableEffect
{

    public override void InitializeEffect(EHEffectManagerComponent EffectManager)
    {
        base.InitializeEffect(EffectManager);
        EffectType = EEffectType.Combo;
        EffectManager.OnEffectRemoved += OnHitstunEffectRemoved;
    }

    public override void OnStackCountUpdated()
    {
        Debug.Log("Combo Stack Count: " + StackCount);
    }

    public void OnHitstunEffectRemoved(EEffectType EffectType)
    {
        if (EffectType == EEffectType.Combo)
        {
            ResetStack();
        }
    }
}
