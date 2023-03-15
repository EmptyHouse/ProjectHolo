using EmptyHouseGames.ProjectHolo;
using EmptyHouseGames.ProjectHolo.Physics;
using UnityEngine;

public class EHCharacterAttackComponent : EHAttackComponent
{
    private readonly int AnimHitConfirm = Animator.StringToHash("HitConfirm");

    [Header("Grabbing")]
    [Tooltip("The pivot point where we will hold grabbed opponents")]
    public Transform GrabPivot;
    // This will be active during the duration of our grab interaction with the opponent
    public bool AnimIsGrabbing;
    protected EHPlayableCharacter CachedCharacter;

    protected override void Awake()
    {
        base.Awake();
        CachedCharacter = (EHPlayableCharacter)AssociatedActor;
    }


    #region override methods
    protected override bool OnAttack(EHHitbox OurHitbox, EHHitbox OtherHurtbox)
    {
        bool WasHit = base.OnAttack(OurHitbox, OtherHurtbox);
        // May want to consider moving this value to be persisted between children so we don't always have to call this function multiple times
        CharacterAnimator.SetDrawOrder(EDrawLayer.TopCharacter);
        GetHitDataFromCurrentAnimation(out FHitData CharacterHitData);
        // CharacterHitData.Damage = //Adjust damage here...
        CharacterAnimator.StartTriggerBuffer(AnimHitConfirm, CharacterHitData.HitFreezeFrames + 5);
        EHPlayableCharacter OtherCharacter = (EHPlayableCharacter)OtherHurtbox.CachedHitboxComponent.GetAssociatedActor();
        
        // If the opponent is along a wall knockback will also be applied to our character
        if (OtherCharacter && OtherCharacter.BoxCollider2D.r_WallCollisionState != EWallCollision.None && !CachedCharacter.MovementComponent.IsInAir)
        {
            EHKnockbackEffect KnockbackEffect = ScriptableObject.CreateInstance<EHKnockbackEffect>();
            KnockbackEffect.KnockbackVelocity = new FVector2(Mathf.Sign(-GetActorLocalScale().X) * CharacterHitData.Knockback.x, 
                CachedCharacter.ActorPhysics.Velocity.Y);
            KnockbackEffect.SetDurationFrames(CharacterHitData.HitStunFrames + CharacterHitData.HitFreezeFrames);
            CachedCharacter.EffectManagerComponent.ApplyEffect(KnockbackEffect);
        }

        if (!WasHit)
        {
            CachedCharacter.CharacterController.PlayerState.IncrementComboCount(CharacterHitData.Damage);
            CachedCharacter.CharacterController.PlayerState.IncrementMeter(CharacterHitData.MeterToAdd);
        }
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
    
    #region grabbing methods

    private void GrabSuccess(EHCharacterDamageableComponent OtherDamagedCharacter)
    {
        OtherDamagedCharacter.SetActorPosition(GrabPivot.position);
    }
    #endregion grabbing methods

    protected void ApplyKnockback(EHPlayableCharacter Character, ref FHitData HitData)
    {
        
    }
    
    #region event functions
    
    #endregion event functions
    private EHPlayableCharacter GetOpponentCharacter()
    {
        return CachedCharacter.CachedOpponent;
    }
}
