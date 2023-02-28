using System.Collections;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo;
using EmptyHouseGames.ProjectHolo.Physics;
using Unity.VisualScripting;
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
    protected override void OnAttack(EHHitbox OurHitbox, EHHitbox OtherHurtbox)
    {
        base.OnAttack(OurHitbox, OtherHurtbox);
        // May want to consider moving this value to be persisted between children so we don't always have to call this function multiple times
        CharacterAnimator.SetDrawOrder(EDrawLayer.TopCharacter);
        GetHitDataFromCurrentAnimation(out FHitData CharacterHitData);
        CharacterAnimator.StartTriggerBuffer(AnimHitConfirm, CharacterHitData.HitFreezeFrames + 5);
        EHPlayableCharacter Character = (EHPlayableCharacter)OtherHurtbox.CachedHitboxComponent.GetAssociatedActor();
        
        // If the opponent is along a wall knockback will also be applied to our character
        if (Character && Character.BoxCollider2D.r_WallCollisionState != EWallCollision.None)
        {
            EHKnockbackEffect KnockbackEffect = ScriptableObject.CreateInstance<EHKnockbackEffect>();
            KnockbackEffect.KnockbackVelocity = new FVector2(Mathf.Sign(-GetActorLocalScale().X) * CharacterHitData.Knockback.x, 
                CachedCharacter.CharacterPhysics.Velocity.Y);
            KnockbackEffect.SetDurationFrames(CharacterHitData.HitStunFrames);
            CachedCharacter.EffectManagerComponent.ApplyEffect(KnockbackEffect);
        }
        // apply hitstun


        // if (CharacterHitData.AttackType == EAttackType.Grab)
        // {
        //     if (OtherHitboxComponent.DamageableComponent is EHCharacterDamageableComponent EnemyDamageComponent)
        //     {
        //         GrabSuccess(EnemyDamageComponent);
        //     }
        // }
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
    // This can be used in the case that we want to apply our hit data directly to our opponent.
    // This can be useful in cases where our opponent is guaranteed to be hit even without interacting with our hitbox intersections
    public void OnAttackOpponentCharacter()
    {
        EHPlayableCharacter OpponentCharacter = GetOpponentCharacter();
        FHitData HitData;
        GetHitDataFromCurrentAnimation(out HitData);
        ApplyDamageToOpponent(OpponentCharacter.DamageComponent, HitData);
    }
    #endregion event functions
    private EHPlayableCharacter GetOpponentCharacter()
    {
        return CachedCharacter.CachedOpponent;
    }
}
