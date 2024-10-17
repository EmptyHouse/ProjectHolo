using EmptyHouseGames.ProjectHolo;
using UnityEngine;

[CreateAssetMenu(fileName = "ParryEffect", menuName = "GameplayEffects/ParryEffect", order = 1)]
public class EHParryEffect : EHEffect
{
    [SerializeField] private AnimationClip ParryEndClip;
    [SerializeField] private EHCameraShakeEffect CameraShakeEffect;
    [SerializeField] private int FramesToFreezeOpponent;
    
    public override void OnBeginEffect()
    {
        base.OnBeginEffect();
        int FramesFromParryClip = Mathf.RoundToInt(ParryEndClip.length / EHTime.FixedDeltaTime);
        EHLocalGameMode GameMode = GetLocalGameMode();
        EHHitFreezeEffect HitFreeze =
            EHGameInstance.Instance.SpawnPoolManager.SpawnEffect(GameMode.DefaultHitFreezEffect);
        HitFreeze.SetDurationFrames(FramesFromParryClip + FramesToFreezeOpponent);
        r_EffectManagerComponent.ApplyEffect(HitFreeze);
        if (CameraShakeEffect)
        {
            if (GameMode)
            {
                GameMode.MainGameCamera.StartCameraShake(CameraShakeEffect);
            }
        }

        r_ReadyToRemove = true;
    }
    
}
