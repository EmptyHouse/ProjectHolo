using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHHitFreezeEffect : EHEffect
{
    public int FramesRemainingForHitFreeze;

    public override void InitializeEffect(EHEffectManagerComponent EffectManagerComponentComponent)
    {
        base.InitializeEffect(EffectManagerComponentComponent);
        foreach (EHEffect Effect in EffectManagerComponentComponent.GetActiveEffects())
        {
            if (Effect is EHHitFreezeEffect && Effect != this)
            {
                EffectManagerComponentComponent.RemoveEffect(Effect);
            }
        }
    }

    public override void OnBeginEffect()
    {
        base.OnBeginEffect();
        EHActor AssociatedActor = EffectManagerComponentComponent.GetAssociatedActor();
        AssociatedActor.SetActorTimeScale(0);
    }

    public override void TickEffect()
    {
        base.TickEffect();
        --FramesRemainingForHitFreeze;
        if (FramesRemainingForHitFreeze <= 0)
        {
            readyToRemove = true;
        }
    }

    public override void OnEndEffect()
    {
        base.OnEndEffect();
        EHActor AssociatedActor = EffectManagerComponentComponent.GetAssociatedActor();
        AssociatedActor?.SetActorTimeScale(1);
    }
}
