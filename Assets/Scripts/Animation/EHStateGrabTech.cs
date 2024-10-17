using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "GrabTechState", menuName = "StateMachine/GrabTechState", order = 1)]
public class EHStateGrabTech : EHState
{
    private static readonly int Anim_GrabBreak = Animator.StringToHash("GrabBreak");
    
    public override void OnStateEnter()
    {
        base.OnStateEnter();
        EHPlayableCharacter AssociatedCharacter = (EHPlayableCharacter)StateMachine.GetAssociatedActor();
        EHBaseController EnemyController = AssociatedCharacter.CharacterController.GetOpponentController();
        if (!EnemyController) return;
        
        EHPlayableCharacter EnemyCharacter = EnemyController.PossessedCharacter;
        EnemyCharacter.ActorStateMachine.PlayState(Anim_GrabBreak);
        AssociatedCharacter.AttackComponent.CachedAttackTable.GetHitDataFromAnimationId(ClipDataList[0].GetClipHashIdAtIndex(0), 0, out FHitData HitData);
        EHKnockbackEffect KnockbackEffect = EHGameInstance.Instance.SpawnPoolManager.SpawnEffect(GetDefaultKnockbackEffect());
        KnockbackEffect.r_KnockbackVelocity = Mathf.Sign(AssociatedCharacter.GetScale().X) * HitData.Knockback;
        KnockbackEffect.SetDurationFrames(HitData.HitStunFrames);
        EnemyCharacter.EffectManagerComponent.ApplyEffect(KnockbackEffect);
        AssociatedCharacter.CharacterController.PlayerState.OnEventNotice.Invoke(EEventNoticeType.ThrowBreak);
    }

    private EHKnockbackEffect GetDefaultKnockbackEffect()
    {
        EHLocalGameMode GameMode = EHGameInstance.Instance.GameMode as EHLocalGameMode;
        return GameMode.DefaultKnockbackEffect;
    }
}
