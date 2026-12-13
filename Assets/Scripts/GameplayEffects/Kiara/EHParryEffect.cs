using EmptyHouseGames.ProjectHolo.Managers;
using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.GameplayEffects
{
    [CreateAssetMenu(fileName = "ParryEffect", menuName = "GameplayEffects/ParryEffect", order = 1)]
    public class EHParryEffect : EHEffect
    {
        [SerializeField] private AnimationClip ParryEndClip;
        [SerializeField] private EHCameraShakeEffect CameraShakeEffect;
        [SerializeField] private int FramesToFreezeOpponent;
        // NOTE: maybe find a way to exclude effects that don't need to be serialized since this is only active in the frame that it is used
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
}

