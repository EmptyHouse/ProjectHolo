using System;
using UnityEngine;

[Serializable]
public class EHHitstunEffect : EHEffect
{
    private readonly int Anim_Hitstun = Animator.StringToHash("HitStun");

    private readonly int Anim_WasHit = Animator.StringToHash("WasHit");
    // Serialize
    public int FramesRemainingForHitstun;

    public override void InitializeEffect(EHEffectManagerComponent EffectManagerComponentComponent)
    {
        base.InitializeEffect(EffectManagerComponentComponent);
        EffectType = EEffectType.HitStun;
    }

    public override void OnBeginEffect()
    {
        base.OnBeginEffect();
        EHActor AssociatedActor = EffectManagerComponent.GetAssociatedActor();
        AssociatedActor?.CharacterAnimator?.SetTrigger(Anim_WasHit);
        AssociatedActor?.CharacterAnimator?.SetBool(Anim_Hitstun, true);
        AssociatedActor?.CharacterAnimator.UpdateAnimatorZeroTime();
        readyToRemove = false;
    }

    public override void TickEffect()
    {
        base.TickEffect();
        --FramesRemainingForHitstun;
        if (FramesRemainingForHitstun <= 0)
        {
            readyToRemove = true;
        }
    }

    public override void OnEndEffect()
    {
        base.OnEndEffect();
        EHActor AssociatedActor = EffectManagerComponent.GetAssociatedActor();
        AssociatedActor?.CharacterAnimator?.SetBool(Anim_Hitstun, false);
        EHPlayableCharacter PlayableCharacter = (EHPlayableCharacter) AssociatedActor;
        if (PlayableCharacter)
        {
            EHBaseController opponentController = EHGameInstance.Instance.GameState.GetOpponentController(PlayableCharacter.CharacterController);
            opponentController.PlayerState.ResetComboCount();
        }
    }
}
