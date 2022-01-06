using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHCharacterDamageableComponent : EHDamageableComponent, ITickable
{
    public readonly int Anim_Hitstun = Animator.StringToHash("HitStun");

    public class EHCharacterDamageableState : EHDamageableState
    {
        public int RegenHealth;//The health that can be regenerated over time. 
        public int RemainingHitStunFrames;
    }

    protected EHCharacterDamageableState cachedCharacterDamageState;
    protected int RemainingHitStunFrames { get { return cachedCharacterDamageState.RemainingHitStunFrames; } set { cachedCharacterDamageState.RemainingHitStunFrames = value; } }

    protected override void Awake()
    {
        base.Awake();
        cachedCharacterDamageState = (EHCharacterDamageableState)damageState;
    }

    public void Tick()
    {
        if (RemainingHitStunFrames > 0 && --RemainingHitStunFrames <= 0)
        {
            OnHitStunEnd();
        }
    }

    public MonoBehaviour BaseBehaviour { get { return this; } }

    #region override functions
    public override void TakeDamage(FHitData HitData)
    {
        base.TakeDamage(HitData);
        AssociatedActor.ApplyHitFreeze(HitData.HitFreezeFrames);
        if (HitData.HitStunFrames > 0)
        {
            CharacterAnimator.SetBool(Anim_Hitstun, true);
            RemainingHitStunFrames = HitData.HitStunFrames;
        }

    }

    public override void LoadStateHolder(EHStateHolder ReloadedState)
    {
        base.LoadStateHolder(ReloadedState);
    }

    public void OnHitStunEnd()
    {
        CharacterAnimator.SetBool(Anim_Hitstun, false);
    }

    protected override EHDamageableState InitializeDamageableState()
    {
        return new EHCharacterDamageableState();
    }
    #endregion override functions
}
