using System;
using UnityEngine;

[Serializable]
public class EHHitstunEffect : EHEffect
{
    private readonly int Anim_Hitstun = Animator.StringToHash("HitStun");
    // Serialize
    public int FramesRemainingForHitstun;

    public override void InitializeEffect(EHEffectManagerComponent EffectManagerComponentComponent)
    {
        base.InitializeEffect(EffectManagerComponentComponent);
        shouldReplaceEffect = true;
        EffectType = EEffectType.HitStun;
    }

    public override void OnBeginEffect()
    {
        base.OnBeginEffect();
        EHActor AssociatedActor = EffectManagerComponentComponent.GetAssociatedActor();
        AssociatedActor?.CharacterAnimator?.SetBool(Anim_Hitstun, true);
        AssociatedActor?.CharacterAnimator?.UpdateAnimatorZeroTime();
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
        EHActor AssociatedActor = EffectManagerComponentComponent.GetAssociatedActor();
        AssociatedActor?.CharacterAnimator?.SetBool(Anim_Hitstun, false);
    }
}
