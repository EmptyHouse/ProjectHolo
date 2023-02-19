using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHHitFreezeEffect : EHEffect
{
    public int FramesRemainingForHitFreeze;
    public bool ShakeCharacter;
    private const float OffsetCharacterShake = .1f;

    public override void InitializeEffect(EHEffectManagerComponent EffectManagerComponentComponent)
    {
        base.InitializeEffect(EffectManagerComponentComponent);
        shouldReplaceEffect = true;
        EffectType = EEffectType.HitFreeze;
    }

    public override void OnBeginEffect()
    {
        base.OnBeginEffect();
        EHActor AssociatedActor = EffectManagerComponentComponent.GetAssociatedActor();
        AssociatedActor.SetActorTimeScale(0);
        // Update the animation to the next frame
    }

    public override void TickEffect()
    {
        base.TickEffect();
        
        --FramesRemainingForHitFreeze;
        if (ShakeCharacter)
        {
            EHActor AssociatedActor = EffectManagerComponentComponent.GetAssociatedActor();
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
        EHActor AssociatedActor = EffectManagerComponentComponent.GetAssociatedActor();
        AssociatedActor?.SetActorTimeScale(1);
    }
}
