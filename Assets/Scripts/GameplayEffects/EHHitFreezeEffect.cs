using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHHitFreezeEffect : EHEffect
{
    public bool ShakeCharacter = false;
    private const float OffsetCharacterShake = .05f;

    public override void InitializeEffect(EHEffectManagerComponent EffectManagerComponentComponent)
    {
        base.InitializeEffect(EffectManagerComponentComponent);
        EffectType = EEffectType.HitFreeze;
        DurationType = EEffectDuration.Duration;
    }

    public override void OnBeginEffect()
    {
        base.OnBeginEffect();
        EHActor AssociatedActor = EffectManagerComponent.GetAssociatedActor();
        AssociatedActor.SetActorTimeScale(0);
    }

    public override void TickEffect()
    {
        base.TickEffect();
        
        if (ShakeCharacter)
        {
            EHActor AssociatedActor = EffectManagerComponent.GetAssociatedActor();
            AssociatedActor.SpriteComponent.transform.localPosition = Vector2.right * (Mathf.Sin(r_FramesPassed * Mathf.PI / 2f + (Mathf.PI / 2f)) * OffsetCharacterShake);
        }
    }

    public override void OnEndEffect()
    {
        base.OnEndEffect();
        EHActor AssociatedActor = EffectManagerComponent.GetAssociatedActor();
        if (AssociatedActor is EHPlayableCharacter)
        {
            EHPlayableCharacter Char = (EHPlayableCharacter) AssociatedActor;
            EHPlayableCharacter Opponent = EHGameInstance.Instance.GameState.GetOpponentController(Char.CharacterController).PossessedCharacter;
            if (Opponent.EffectManagerComponent.ContainsEffectOfType(EEffectType.Super))
            {
                return;
            }
        }
        AssociatedActor?.SetActorTimeScale(1);
        AssociatedActor.SpriteComponent.transform.localPosition = Vector2.zero;
    }
}
