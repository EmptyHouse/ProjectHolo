using EmptyHouseGames.ProjectHolo;
using EmptyHouseGames.ProjectHolo.Physics;
using UnityEngine;
using UnityEngine.Events;

public class EHCharacterAttackComponent : EHAttackComponent
{
    private readonly int AnimHitConfirm = Animator.StringToHash("HitConfirm");
    private readonly int Anim_GrabId = Animator.StringToHash("GrabId");
    
    [Header("Grabbing")]
    [Tooltip("The pivot point where we will hold grabbed opponents")]
    public Transform GrabPivot;
    // This will be active during the duration of our grab interaction with the opponent
    public bool AnimIsGrabbing;
    protected EHPlayableCharacter CachedCharacter;
    public UnityAction OnCharacterLandedCounter;

    protected override void Awake()
    {
        base.Awake();
        CachedCharacter = (EHPlayableCharacter)AssociatedActor;
    }


    #region override methods
    protected override bool OnAttack(EHHitbox OurHitbox, EHHitbox OtherHurtbox)
    {
        GetHitDataFromCurrentAnimation(out FHitData CharacterHitData);
        if (VerifyGrab(CharacterHitData, OtherHurtbox, out bool WasGrabbed))
        {
            return WasGrabbed;
        }
        bool WasHit = base.OnAttack(OurHitbox, OtherHurtbox);
        // May want to consider moving this value to be persisted between children so we don't always have to call this function multiple times
        CharacterAnimator.SetDrawOrder(EDrawOrder.TopCharacter);
        // CharacterHitData.Damage = //Adjust damage here...
        CharacterAnimator.SetTrigger(AnimHitConfirm, CharacterHitData.HitFreezeFrames + 5);
        // EHPlayableCharacter OtherCharacter = (EHPlayableCharacter)OtherHurtbox.CachedHitboxComponent.GetAssociatedActor();
        
        // If the opponent is along a wall knockback will also be applied to our character
        // if (OtherCharacter && OtherCharacter.BoxCollider2D.r_WallCollisionState != EWallCollision.None && !CachedCharacter.MovementComponent.r_IsInAir)
        // {
        //     EHKnockbackEffect KnockbackEffect = ScriptableObject.CreateInstance<EHKnockbackEffect>();
        //     KnockbackEffect.KnockbackVelocity = new FVector2(Mathf.Sign(-GetActorLocalScale().X) * CharacterHitData.Knockback.x, 
        //         CachedCharacter.ActorPhysics.Velocity.Y);
        //     KnockbackEffect.SetDurationFrames(CharacterHitData.HitStunFrames + CharacterHitData.HitFreezeFrames);
        //     CachedCharacter.EffectManagerComponent.ApplyEffect(KnockbackEffect);
        // }
        // apply hitstun


        // if (CharacterHitData.AttackType == EAttackType.Grab)
        // {
        //     if (OtherHitboxComponent.DamageableComponent is EHCharacterDamageableComponent EnemyDamageComponent)
        //     {
        //         GrabSuccess(EnemyDamageComponent);
        //     }
        // }
        return WasHit;
    }
    #endregion override methods

    private bool VerifyGrab(FHitData HitData, EHHitbox OtherHurtbox, out bool WasGrabbed)
    {
        WasGrabbed = false;
        if (HitData.AttackType != EAttackType.Grab) return false;
        if (OtherHurtbox.CachedHitboxComponent.GetAssociatedActor() is EHPlayableCharacter)
        {
            EHPlayableCharacter OpponentCharacter = (EHPlayableCharacter)OtherHurtbox.CachedHitboxComponent
                .GetAssociatedActor();
            // Can't grab character if they are in hitstun
            if (OpponentCharacter.EffectManagerComponent.ContainsEffectOfType(EEffectType.HitStun))
            {
                WasGrabbed = false;
                return true;
            }
            
            if (!OpponentCharacter.MovementComponent.r_IsInAir)
            {
                int HorizontalInput = CachedCharacter.CharacterController.GetHorizontalAxis();
                if (HorizontalInput != 0 && CachedCharacter.BoxCollider2D.r_WallCollisionState == EWallCollision.None)
                {
                    CachedCharacter.MovementComponent.SetIsFacingLeft(HorizontalInput < 0, true);
                    OpponentCharacter.MovementComponent.SetIsFacingLeft(
                        !CachedCharacter.MovementComponent.r_IsFacingLeft, true);
                }
                OpponentCharacter.ActorStateMachine.SetInteger(Anim_GrabId, (int)CachedCharacter.GetCharacterType());
                CachedCharacter.ActorStateMachine.SetTrigger(AnimHitConfirm, 5);
                CachedCharacter.ActorPhysics.Velocity = FVector2.Zero;
                OpponentCharacter.ActorPhysics.Velocity = FVector2.Zero;
                WasGrabbed = true;
                OpponentCharacter.SetLocationIgnoreSweep(GrabPivot.position);
                EHHitstunEffect HitstunEffect = ScriptableObject.CreateInstance<EHHitstunEffect>();
                HitstunEffect.HitData = HitData;
                HitstunEffect.WasBlocked = false;
                HitstunEffect.HitStunType = EHCharacterDamageableComponent.EHitStunType.Grab;
                OpponentCharacter.EffectManagerComponent.RemoveEffectByType(EEffectType.Knockback);
                CachedCharacter.EffectManagerComponent.RemoveEffectByType(EEffectType.Knockback);
                OpponentCharacter.EffectManagerComponent.ApplyEffect(HitstunEffect);
            }
        }
        return true;
    }

    [SerializeField]
    private EHKnockbackEffect PushBlockKnockback;
    public void OnStartPushBlock()
    {
        if (!CachedCharacter.CharacterController.PlayerState.AttemptUseMeter(1))
        {
            return;
        }

        if (PushBlockKnockback == null)
        {
            Debug.LogWarning("PushBlock has not been setup for our CharacterAttackComponent");
            return;
        }

        float PushBlockDirection = Mathf.Sign(GetActorLocalScale().X);
        
        EHKnockbackEffect KnockbackEffect = Instantiate(PushBlockKnockback);
        KnockbackEffect.KnockbackVelocity =
            new Vector2(KnockbackEffect.KnockbackVelocity.X * PushBlockDirection,
                KnockbackEffect.KnockbackVelocity.Y);
        GetOpponentCharacter().EffectManagerComponent.ApplyEffect(KnockbackEffect);
        EHHitFX VisualFX = AssociatedActor.SpawnActor(EHGameInstance.Instance.VisualFX, GetActorPosition());
        VisualFX?.StartHitFX(EHitFXType.PushBlock, PushBlockDirection < 0);
    }
    
    #region grabbing methods

    private void GrabSuccess(EHCharacterDamageableComponent OtherDamagedCharacter)
    {
        OtherDamagedCharacter.SetActorPosition(GrabPivot.position);
    }
    #endregion grabbing methods

    public override bool ApplyDamageToOpponent(EHDamageableComponent DamageComponent, FHitData CharacterHitData)
    {
        int ComboCount = CachedCharacter.CharacterController.PlayerState.ComboData.ComboCount;
        CharacterHitData.Damage = (int)(EHGameInstance.Instance.GetScaledDamageAtIndex(ComboCount) * CharacterHitData.Damage);
        return base.ApplyDamageToOpponent(DamageComponent, CharacterHitData);
    }


    #region event functions
    
    #endregion event functions
    private EHPlayableCharacter GetOpponentCharacter()
    {
        return CachedCharacter.CachedOpponent;
    }
}
