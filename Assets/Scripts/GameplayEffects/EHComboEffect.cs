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
        // If a character is no longer in hitstun, it should no longer be considered a true combo
        if (EffectType == EEffectType.HitStun)
        {
            ResetStack();
        }
    }
}
