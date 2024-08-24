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
        EHHitFreezeEffect HitFreeze = ScriptableObject.CreateInstance<EHHitFreezeEffect>();
        HitFreeze.SetDurationFrames(FramesFromParryClip + FramesToFreezeOpponent);
        EffectManagerComponent.ApplyEffect(HitFreeze);
        if (CameraShakeEffect)
        {
            EHLocalGameMode LocalGameMode = GetLocalGameMode();
            if (LocalGameMode)
            {
                LocalGameMode.MainGameCamera.StartCameraShake(CameraShakeEffect);
            }
        }

        r_ReadyToRemove = true;
    }

    private EHLocalGameMode GetLocalGameMode()
    {
        if (EHGameInstance.Instance.GameMode is EHLocalGameMode)
        {
            return (EHLocalGameMode) EHGameInstance.Instance.GameMode;
        }

        return null;
    }
}
