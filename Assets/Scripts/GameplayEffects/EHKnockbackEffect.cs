using System.Collections;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo;
using UnityEngine;

[CreateAssetMenu(fileName = "KnockbackEffect", menuName = "GameplayEffects/StandardEffects/Knockback", order = 1)]
public class EHKnockbackEffect : EHEffect
{
    public FVector2 KnockbackVelocity;
    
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
        Actor.ActorPhysics.Velocity = KnockbackVelocity;
        Actor.MovementComponent.AnimIgnoreMovementUpdate = true;
    }

    public override void OnEndEffect()
    {
        base.OnEndEffect();
        EHPlayableCharacter Actor = (EHPlayableCharacter) EffectManagerComponent.GetAssociatedActor();
        Actor.MovementComponent.AnimIgnoreMovementUpdate = false;
    }
    
    public override void TickEffect()
    {
        base.TickEffect();
        EHPlayableCharacter Actor = (EHPlayableCharacter)EffectManagerComponent.GetAssociatedActor();
        EHBaseController OpponentController = Actor.CharacterController.GetOpponentController();
        EHPlayableCharacter OpponentCharacter = OpponentController.PossessedCharacter;
        if (Actor.MovementComponent.r_IsInAir || OpponentCharacter.MovementComponent.r_IsInAir)
        {
            readyToRemove = true;
            return;
        }
        FVector2 UpdatedVelocity = Actor.ActorPhysics.Velocity;
        UpdatedVelocity.X = KnockbackVelocity.X;
        Actor.ActorPhysics.Velocity = UpdatedVelocity;
    }
}
