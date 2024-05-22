using System.Collections;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo;
using UnityEngine;
using UnityEngine.Serialization;

[CreateAssetMenu(fileName = "GuraTridentEffect", menuName = "GameplayEffects/Gura/GuraTridentEffect", order = 1)]
public class EHTridentHoldEffect : EHEffect
{
    [FormerlySerializedAs("GravityScale")] [SerializeField]
    private float AdjustedGravityScale = 0.5f;
    private float OriginalGravityValue;

    public override void InitializeEffect(EHEffectManagerComponent EffectManagerComponent)
    {
        base.InitializeEffect(EffectManagerComponent);
        EffectType = EEffectType.GuraTridentHold;
        DurationType = EEffectDuration.Duration;
    }

    public override void OnBeginEffect()
    {
        base.OnBeginEffect();
        EHPhysics2D Physics = EffectManagerComponent.GetAssociatedActor().ActorPhysics;
        if (Physics != null)
        {
            Physics.Velocity = new FVector2(0, 0);
            OriginalGravityValue = Physics.GravityScale;
            Physics.GravityScale = OriginalGravityValue * AdjustedGravityScale;
        }
    }

    public override void OnEndEffect()
    {
        EHPhysics2D Physics = EffectManagerComponent.GetAssociatedActor().ActorPhysics;
        if (Physics != null)
        {
            Physics.GravityScale = OriginalGravityValue;
        }
    }
}
