using System.Collections;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo;
using UnityEngine;
using EmptyHouseGames.ProjectHolo.Physics;

[CreateAssetMenu(fileName = "KnockbackEffect", menuName = "GameplayEffects/StandardEffects/Knockback", order = 1)]
public class EHKnockbackEffect : EHEffect
{
    public EHActor KnockbackInstigator;
    public FVector2 KnockbackVelocity;
    public FHitData HitData { get; set; }
    private EHPlayableCharacter TargetCharacterForKnockback;
    private EHPlayableCharacter CachedOpponentCharacter;
    
    public override void InitializeEffect(EHEffectManagerComponent EffectManagerComponent)
    {
        base.InitializeEffect(EffectManagerComponent);
        EffectType = EEffectType.Knockback;
        DurationType = EEffectDuration.Duration;
    }

    public override void OnBeginEffect()
    {
        base.OnBeginEffect();
        EHPlayableCharacter Actor = (EHPlayableCharacter)EffectManagerComponent.GetAssociatedActor();
        TargetCharacterForKnockback = Actor;
        EHBaseController OpponentController = Actor.CharacterController.GetOpponentController();
        EHPlayableCharacter OpponentCharacter = OpponentController.PossessedCharacter;
        float XKnockbackCheck = KnockbackVelocity.X * (int)(Actor.BoxCollider2D.r_WallCollisionState);
        if (XKnockbackCheck > 0.001f)
        {
            
            
            if (KnockbackInstigator == OpponentCharacter &&
                !OpponentCharacter.MovementComponent.r_IsInAir
                && OpponentCharacter.ActorPhysics.Velocity.Y < .001f)
            {
                // The only time we won't give knockback to an opponent is if its a grab state
                int AttackId = OpponentCharacter.ActorStateMachine.GetCurrentAnimationId();
                if (!OpponentCharacter.ActorStateMachine.GetStateById(AttackId).IsGrabState)
                {
                    ApplyKnockbackEffectToOpponent(OpponentCharacter.EffectManagerComponent);
                }
            }
            
        }
        TargetCharacterForKnockback.ActorPhysics.Velocity = KnockbackVelocity;
        TargetCharacterForKnockback.MovementComponent.AnimIgnoreMovementUpdate = true;
    }

    public override void OnEndEffect()
    {
        base.OnEndEffect();
        TargetCharacterForKnockback.MovementComponent.AnimIgnoreMovementUpdate = false;
    }
    
    public override void TickEffect()
    {
        base.TickEffect();
        if (TargetCharacterForKnockback.MovementComponent.r_IsInAir || 
            TargetCharacterForKnockback.ActorPhysics.Velocity.Y > 0f)
        {
            r_ReadyToRemove = true;
            return;
        }
        FVector2 UpdatedVelocity = TargetCharacterForKnockback.ActorPhysics.Velocity;
        UpdatedVelocity.X = KnockbackVelocity.X;
        TargetCharacterForKnockback.ActorPhysics.Velocity = UpdatedVelocity;
    }

    private void ApplyKnockbackEffectToOpponent(EHEffectManagerComponent OpponentEffectManager)
    {
        EHKnockbackEffect OpponentKnockbackEffect = CreateInstance<EHKnockbackEffect>();
        OpponentKnockbackEffect.KnockbackInstigator = KnockbackInstigator;
        float XVelocity = -KnockbackVelocity.X;
        OpponentKnockbackEffect.KnockbackVelocity = new FVector2(XVelocity, 0);
        OpponentKnockbackEffect.DurationFrames = DurationFrames;
        OpponentEffectManager.ApplyEffect(OpponentKnockbackEffect);
        r_ReadyToRemove = true;
    }
}
