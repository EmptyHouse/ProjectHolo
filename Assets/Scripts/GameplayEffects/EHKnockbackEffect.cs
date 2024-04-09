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
    private EHPlayableCharacter TargetCharacterForKnockback;
    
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
        if (Actor.BoxCollider2D.r_WallCollisionState != EWallCollision.None)
        {
            EHBaseController OpponentController = Actor.CharacterController.GetOpponentController();
            EHPlayableCharacter OpponentCharacter = OpponentController.PossessedCharacter;
            if (KnockbackInstigator == OpponentCharacter &&
                !OpponentCharacter.MovementComponent.r_IsInAir)
            {
                // Still want to apply a knockback to the base actor regardless
                Actor.ActorPhysics.Velocity = KnockbackVelocity;
                TargetCharacterForKnockback = OpponentCharacter;
                KnockbackVelocity.X = -KnockbackVelocity.X;
                KnockbackVelocity.Y = TargetCharacterForKnockback.ActorPhysics.Velocity.Y;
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
}
