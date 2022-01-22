using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using EmptyHouseGames.ProjectHolo;

public class EHCharacterDamageableComponent : EHDamageableComponent, ITickable
{
    public readonly int Anim_Hitstun = Animator.StringToHash("HitStun");

    public class EHCharacterDamageableState : EHDamageableState
    {
        public int RegenHealth;//The health that can be regenerated over time. 
        public int HitstunEndFrame = -1;
    }

    protected EHCharacterDamageableState cachedCharacterDamageState;
    protected int HitstunEndFrame { get { return cachedCharacterDamageState.HitstunEndFrame; } set { cachedCharacterDamageState.HitstunEndFrame = value; } }
    // Make sure these are added to save state if this works
    private bool HitFromLeft = false;
    private FVector2 Knockback;

    protected override void Awake()
    {
        base.Awake();
        cachedCharacterDamageState = (EHCharacterDamageableState)damageState;
    }

    public void Tick()
    {
        if (EHGameInstance.Instance.GameState.CurrentFrame == HitstunEndFrame)
        {
            OnHitStunEnd();
        }
        if (HitstunEndFrame > EHGameInstance.Instance.GameState.CurrentFrame)
        {
            CachedPhysics.Velocity = new FVector2((HitFromLeft ? 1 : -1) * Knockback.X, Knockback.Y);
        }
    }

    public MonoBehaviour BaseBehaviour { get { return this; } }

    #region override functions
    public override void TakeDamage(EHAttackComponent AttackSource, FHitData HitData)
    {
        base.TakeDamage(AttackSource, HitData);
        AssociatedActor.ApplyHitFreeze(HitData.HitFreezeFrames);
        if (HitData.HitStunFrames > 0)
        {
            CharacterAnimator.SetBool(Anim_Hitstun, true);
            CharacterAnimator.UpdateAnimator();
            HitstunEndFrame = EHGameInstance.Instance.GameState.CurrentFrame + HitData.HitStunFrames;
            HitFromLeft = AttackSource.GetActorPosition().X - GetActorPosition().X < 0;
            Knockback = HitData.Knockback;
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
