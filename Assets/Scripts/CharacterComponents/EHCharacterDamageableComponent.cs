using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using EmptyHouseGames.ProjectHolo;

public class EHCharacterDamageableComponent : EHDamageableComponent, ITickable
{
    public enum EHitStunType
    {
        None,
        HitStun,
        ShieldStun,
    }

    public readonly int AnimHitConfirm = Animator.StringToHash("HitConfirm");
    public readonly int AnimHitType = Animator.StringToHash("HitType");
    public readonly int AnimHitStun = Animator.StringToHash("HitStun");
    public readonly int AnimShieldStun = Animator.StringToHash("ShieldStun");
    public readonly int AnimWasHit = Animator.StringToHash("WasHit");

    public class EHCharacterDamageableState : EHDamageableState
    {
        public int RegenHealth;//The health that can be regenerated over time. 
        public int HitstunEndFrame = -1;
        public int ShieldStunFrames = -1;
        public bool IsGrabbed = false;
        public EHitStunType HitStunType = EHitStunType.None;

    }

    // Mark this value true if we can block
    public bool AnimCanBlock = false;
    
    protected EHCharacterDamageableState CharacterDamageState;
    protected int HitStunEndFrame 
    { 
        get => CharacterDamageState.HitstunEndFrame;
        set => CharacterDamageState.HitstunEndFrame = value;
    }
    protected EHitStunType HitStunType
    {
        get => CharacterDamageState.HitStunType;
        set => CharacterDamageState.HitStunType = value;
    }
    // Make sure these are added to save state if this worksatta
    private bool HitFromLeft = false;
    private FVector2 KnockBack;
    private EHCharacterInputComponent InputComponent;

    protected override void Awake()
    {
        base.Awake();
        InputComponent = GetComponent<EHCharacterInputComponent>();
        CharacterDamageState = (EHCharacterDamageableState)damageState;
    }

    public void Tick()
    {
        if (EHGameInstance.Instance.GameState.CurrentFrame == HitStunEndFrame)
        {
            OnHitStunEnd();
        }
        if (HitStunEndFrame > EHGameInstance.Instance.GameState.CurrentFrame)
        {
            CachedPhysics.Velocity = new FVector2((HitFromLeft ? 1 : -1) * KnockBack.X, KnockBack.Y);
        }
    }

    public MonoBehaviour BaseBehaviour => this;

    #region override functions
    public override bool TakeDamage(EHAttackComponent AttackSource, FHitData HitData)
    {
        base.TakeDamage(AttackSource, HitData);
        AssociatedActor.ApplyHitFreeze(HitData.HitFreezeFrames);
        
        // Apply hitstun
        HitFromLeft = AttackSource.GetActorPosition().X - GetActorPosition().X < 0;
        bool WasBlocking = false;
        if (AnimCanBlock)
        {
            WasBlocking = ((HitFromLeft ? -1 : 1) * InputComponent.GetInputDirection().X) < 0;
        }

        HitStunType = WasBlocking ? EHitStunType.ShieldStun : EHitStunType.HitStun;
        int HitStunFrames = WasBlocking ? HitData.ShieldStunFrames : HitData.HitStunFrames;
        if (HitStunFrames <= 0) return false;
        CharacterAnimator.SetInteger(AnimHitStun, (int)HitStunType);
        CharacterAnimator.SetTrigger(AnimHitConfirm);
        CharacterAnimator.SetInteger(AnimHitType, (int)HitData.AttackType);
        CharacterAnimator.UpdateAnimator();
        HitStunEndFrame = EHGameInstance.Instance.GameState.CurrentFrame + HitStunFrames;
        KnockBack = HitData.Knockback;
        return true;
    }

    public void OnIsGrabEnded()
    {
        
    }

    public override void LoadStateHolder(EHStateHolder ReloadedState)
    {
        base.LoadStateHolder(ReloadedState);
    }

    private void OnHitStunEnd()
    {
        HitStunType = EHitStunType.None;
        CharacterAnimator.SetInteger(AnimHitStun, (int)HitStunType);
    }

    protected override EHDamageableState InitializeDamageableState()
    {
        return new EHCharacterDamageableState();
    }
    #endregion override functions
}
