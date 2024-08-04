using UnityEngine;

public class EHParryEffect : EHEffect
{
    [SerializeField] private AnimationClip ParryEndClip;
    [SerializeField] private int FramesToFreezeOpponent;

    public override void OnBeginEffect()
    {
        base.OnBeginEffect();
        int FramesFromParryClip = Mathf.RoundToInt(ParryEndClip.length / EHTime.FixedDeltaTime);
        EHHitFreezeEffect HitFreeze = ScriptableObject.CreateInstance<EHHitFreezeEffect>();
        HitFreeze.SetDurationFrames(FramesFromParryClip + FramesToFreezeOpponent);
        EffectManagerComponent.ApplyEffect(HitFreeze);
        r_ReadyToRemove = true;
    }
}
