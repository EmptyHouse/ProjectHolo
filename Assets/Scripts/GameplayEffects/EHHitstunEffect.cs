using System;
using EmptyHouseGames.ProjectHolo.CharacterComponent;
using UnityEngine;

[Serializable]
public class EHHitstunEffect : EHEffect
{
    private static readonly int Anim_Hitstun = Animator.StringToHash("HitStun");
    private static readonly int Anim_VerticalVelocity = Animator.StringToHash("VVelocity");
    private static readonly int Anim_WasHit = Animator.StringToHash("WasHit");
    private static readonly int Anim_HitStunType = Animator.StringToHash("HitType");
    private static readonly int Anim_AttackType = Animator.StringToHash("AttackType");

    
    // Serialize
    public int FramesRemainingForHitstun;
    public EHCharacterDamageableComponent.EHitStunType HitStunType;
    public FHitData HitData;
    public bool WasBlocked;

    public override void InitializeEffect(EHEffectManagerComponent EffectManagerComponentComponent)
    {
        base.InitializeEffect(EffectManagerComponentComponent);
        EffectType = EEffectType.HitStun;
    }

    public override void OnBeginEffect()
    {
        base.OnBeginEffect();
        EHActor AssociatedActor = EffectManagerComponent.GetAssociatedActor();
        if (!AssociatedActor) return;

        if (AssociatedActor.CharacterAnimator)
        {
            AssociatedActor.CharacterAnimator.SetInteger(Anim_HitStunType, (int) HitStunType);
            AssociatedActor.CharacterAnimator.SetTrigger(Anim_WasHit);
            AssociatedActor.CharacterAnimator.SetBool(Anim_Hitstun, true);
            AssociatedActor.CharacterAnimator.SetInteger(Anim_AttackType, (int)HitData.AttackType);
            if (AssociatedActor.ActorPhysics != null)
            {
                AssociatedActor?.CharacterAnimator.SetFloat(Anim_VerticalVelocity, AssociatedActor.ActorPhysics.Velocity.Y);
            }
            AssociatedActor.CharacterAnimator.UpdateAnimationFrame();
        }
        
        // NOTE: revisit this in case we need to manually update the animator after being hit
        //AssociatedActor?.CharacterAnimator.UpdateAnimatorZeroTime();
        readyToRemove = false;
        EHPlayableCharacter AssociatedCharacter = (EHPlayableCharacter) AssociatedActor;
        if (!WasBlocked)
        {
            EHBaseController OpponentController =
                EHGameInstance.Instance.GameState.GetOpponentController(AssociatedCharacter.CharacterController);
            if (OpponentController != null)
            {
                OpponentController.PlayerState.IncrementComboCount(HitData.Damage);
                OpponentController.PlayerState.IncrementMeter(HitData.MeterToAdd);
            }
        }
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
