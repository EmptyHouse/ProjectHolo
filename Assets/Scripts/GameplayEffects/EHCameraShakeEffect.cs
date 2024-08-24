using EmptyHouseGames.ProjectHolo;
using UnityEngine;

[CreateAssetMenu(fileName = "CameraShake", menuName = "GameplayEffects/CameraShake", order = 0)]
public class EHCameraShakeEffect : EHEffect
{
    public float ShakeIntensity;
    public float CameraShakeDecay;
    private EHFollowCamera CameraActor;

    #region override methods
    public override void InitializeEffect(EHEffectManagerComponent EffectManagerComponent)
    {
        base.InitializeEffect(EffectManagerComponent);
        DurationType = EEffectDuration.Duration;
        CameraActor = (EHFollowCamera) EffectManagerComponent.GetAssociatedActor();
        EffectType = EEffectType.CameraShake;
    }

    public override void TickEffect()
    {
        base.TickEffect();
        // Not Rollback friendly... will need to make a deterministic random generator later, but this is purely visual so its k for now
        float X = Random.Range(-1f, 1f);
        float Y = Random.Range(-1f, 1f);
        FVector2 Offset = new FVector2(X, Y) * ShakeIntensity;
        ShakeIntensity -= EHTime.DeltaTime * CameraShakeDecay;
        CameraActor.SetLocalCameraOffset(Offset);
    }

    public override void OnEndEffect()
    {
        base.OnEndEffect();
        CameraActor.SetLocalCameraOffset(FVector2.Zero);
    }

    #endregion override methods
}
