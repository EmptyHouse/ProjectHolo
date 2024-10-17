using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHStateMachineGrabTech : StateMachineBehaviour
{
    private readonly int Anim_GrabBreak = Animator.StringToHash("GrabBreak");
    protected EHPlayableCharacter AssociatedCharacter;

    public override void OnStateEnter(Animator Anim, AnimatorStateInfo StateInfo, int LayerIndex)
    {
        base.OnStateEnter(Anim, StateInfo, LayerIndex);
        throw new NotImplementedException();
        // if (!AssociatedCharacter)
        // {
        //     AssociatedCharacter = Anim.GetComponent<EHPlayableCharacter>();
        // }
        //
        // EHBaseController EnemyController = AssociatedCharacter.CharacterController.GetOpponentController();
        // if (!EnemyController) return;
        //
        // EHPlayableCharacter EnemyCharacter = EnemyController.PossessedCharacter;
        // EnemyCharacter.ActorStateMachine.PlayState(Anim_GrabBreak);
        // AssociatedCharacter.AttackComponent.CachedAttackTable.GetHitDataFromAnimationId(StateInfo.shortNameHash, 0, out FHitData HitData);
        // EHKnockbackEffect KnockbackEffect = ScriptableObject.CreateInstance<EHKnockbackEffect>();
        // KnockbackEffect.r_KnockbackVelocity = Mathf.Sign(AssociatedCharacter.GetScale().X) * HitData.Knockback;
        // KnockbackEffect.SetDurationFrames(HitData.HitStunFrames);
        // EnemyCharacter.EffectManagerComponent.ApplyEffect(KnockbackEffect);
        // AssociatedCharacter.CharacterController.PlayerState.OnEventNotice.Invoke(EEventNoticeType.ThrowBreak);
    }
}
