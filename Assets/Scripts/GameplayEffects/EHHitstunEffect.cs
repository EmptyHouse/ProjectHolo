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

    
    // Serialize
    public EHCharacterDamageableComponent.EHitStunType HitStunType;
    public EHActor Instigator;
    public FHitData HitData;
    public bool WasBlocked;
    private EHActor AssociatedActor;

    public override void InitializeEffect(EHEffectManagerComponent EffectManagerComponentComponent)
    {
        base.InitializeEffect(EffectManagerComponentComponent);
        EffectType = EEffectType.HitStun;
        DurationType = EEffectDuration.Duration;
    }

    public override void OnBeginEffect()
    {
        base.OnBeginEffect();
        AssociatedActor = EffectManagerComponent.GetAssociatedActor();
        if (!AssociatedActor) return;

        if (AssociatedActor.ActorStateMachine)
        {
            AssociatedActor.ActorStateMachine.SetInteger(Anim_HitStunType, (int) HitStunType);
            AssociatedActor.ActorStateMachine.SetTrigger(Anim_WasHit);
            AssociatedActor.ActorStateMachine.SetBool(Anim_Hitstun, true);
            // AssociatedActor.CharacterAnimator.SetInteger(Anim_AttackType, (int)HitData.AttackType);
            if (AssociatedActor.ActorPhysics != null)
            {
                AssociatedActor?.ActorStateMachine.SetFloat(Anim_VerticalVelocity, AssociatedActor.ActorPhysics.Velocity.Y);
            }
            AssociatedActor.ActorStateMachine.UpdateAnimationFrame();
        }
        
        // NOTE: revisit this in case we need to manually update the animator after being hit
        //AssociatedActor?.CharacterAnimator.UpdateAnimatorZeroTime();
        r_ReadyToRemove = false;
        EHPlayableCharacter AssociatedCharacter = (EHPlayableCharacter) AssociatedActor;
        if (!WasBlocked)
        {
            EHBaseController OpponentController =
                EHGameInstance.Instance.GameState.GetOpponentController(AssociatedCharacter.CharacterController);
            if (OpponentController != null)
            {
                OpponentController.PlayerState.IncrementComboCount(HitData.Damage, Instigator);
                
                int HitstunPenalty = OpponentController.PlayerState.GetComboBreakPenalty();
                DurationFrames = Mathf.Max(DurationFrames - HitstunPenalty, 0);
            }
        }
    }

    public override void TickEffect()
    {
        if (AssociatedActor.r_ActorTimeScale <= 0) return;
        base.TickEffect();
    }

    public override void OnEndEffect()
    {
        base.OnEndEffect();
        EHActor AssociatedActor = EffectManagerComponent.GetAssociatedActor();
        AssociatedActor?.ActorStateMachine?.SetBool(Anim_Hitstun, false);
    }
}
