using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHCharacterDamageableComponent : EHDamageableComponent
{

    public class EHCharacterDamageableState : EHDamageableState
    {
        public int RemainingHitStunFrames;
    }


    protected override void Awake()
    {
        base.Awake();
    }

    #region override functions
    public override void TakeDamage(FHitData HitData)
    {
        base.TakeDamage(HitData);
        AssociatedActor.ApplyHitFreeze(HitData.HitFreezeFrames);
    }

    public override void LoadStateHolder(EHStateHolder ReloadedState)
    {
        base.LoadStateHolder(ReloadedState);
    }

    protected override EHDamageableState InitializeDamageableState()
    {
        return new EHCharacterDamageableState();
    }
    #endregion override functions
}
