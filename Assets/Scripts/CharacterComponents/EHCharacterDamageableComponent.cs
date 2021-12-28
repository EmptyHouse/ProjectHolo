using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHCharacterDamageableComponent : EHDamageableComponent, ITickable
{

    public class EHCharacterDamageableState : EHDamageableState
    {
        public int RemainingHitStunFrames;
    }

    private EHCharacterDamageableState CachedCharacterDamageableState;

    protected override void Awake()
    {
        base.Awake();
        damageState = new EHCharacterDamageableState();
        CachedCharacterDamageableState = (EHCharacterDamageableState)damageState;
    }

    #region override functions
    public void Tick()
    {

    }

    public MonoBehaviour BaseBehaviour { get { return this; } }

    public override void TakeDamage(FHitData HitData)
    {
        base.TakeDamage(HitData);

    }

    public override void LoadStateHolder(EHStateHolder ReloadedState)
    {
        base.LoadStateHolder(ReloadedState);
        CachedCharacterDamageableState = (EHCharacterDamageableState)ReloadedState;
    }
    #endregion override functions
    // TO-DO Setup character hitstun logic here
}
