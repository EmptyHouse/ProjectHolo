using System.Collections;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo;
using UnityEngine;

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
        Actor.CharacterPhysics.Velocity = KnockbackVelocity;
        Actor.MovementComponent.AnimIgnoreMovementUpdate = true;
    }

    public override void OnEndEffect()
    {
        base.OnEndEffect();
        EHPlayableCharacter Actor = (EHPlayableCharacter) EffectManagerComponent.GetAssociatedActor();
        Actor.MovementComponent.AnimIgnoreMovementUpdate = false;
        EHDebugUI.Instance.PrintMessage("Knockback Ended", 1);
    }
    
    public override void TickEffect()
    {
        base.TickEffect();
        EHPlayableCharacter Actor = (EHPlayableCharacter)EffectManagerComponent.GetAssociatedActor();
        FVector2 UpdatedVelocity = Actor.CharacterPhysics.Velocity;
        UpdatedVelocity.X = KnockbackVelocity.X;
        Actor.CharacterPhysics.Velocity = KnockbackVelocity;
    }
}
