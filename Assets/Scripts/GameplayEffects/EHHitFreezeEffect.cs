using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHHitFreezeEffect : EHEffect
{
    public int FramesRemainingForHitFreeze = 0;
    public bool ShakeCharacter = false;
    private const float OffsetCharacterShake = .08f;

    public override void InitializeEffect(EHEffectManagerComponent EffectManagerComponentComponent)
    {
        base.InitializeEffect(EffectManagerComponentComponent);
        EffectType = EEffectType.HitFreeze;
    }

    public override void OnBeginEffect()
    {
        base.OnBeginEffect();
        EHActor AssociatedActor = EffectManagerComponent.GetAssociatedActor();
        AssociatedActor.SetActorTimeScale(0);
        // Update the animation to the next frame
    }

    public override void TickEffect()
    {
        base.TickEffect();
        
        --FramesRemainingForHitFreeze;
        if (ShakeCharacter)
        {
            EHActor AssociatedActor = EffectManagerComponent.GetAssociatedActor();
            AssociatedActor.SpriteComponent.transform.localPosition = Vector2.right * 
                        Mathf.Sin(FramesRemainingForHitFreeze * Mathf.PI / 2f + (Mathf.PI / 2f)) * OffsetCharacterShake;
        }
        
        if (FramesRemainingForHitFreeze <= 0)
        {
            readyToRemove = true;
        }
    }

    public override void OnEndEffect()
    {
        base.OnEndEffect();
        EHActor AssociatedActor = EffectManagerComponent.GetAssociatedActor();
        AssociatedActor?.SetActorTimeScale(1);
    }
}
