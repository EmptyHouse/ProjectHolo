using EmptyHouseGames.ProjectHolo.Camera;
using EmptyHouseGames.ProjectHolo.CharacterComponent;

using UnityEngine;
using EmptyHouseGames.ProjectHolo.Network;

namespace EmptyHouseGames.ProjectHolo.GameplayEffects
{
    [CreateAssetMenu(fileName = "CameraShake", menuName = "GameplayEffects/CameraShake", order = 0)]
public class EHCameraShakeEffect : EHEffect
{
    [SerializeField] private float ShakeIntensity;
    [SerializeField] private float CameraShakeDecay;


    private class CameraShakeStateHolder : EffectStateHolder
    {
        public float RealShakeIntensity;
        public EHFollowCamera CameraActor;
    }

    private CameraShakeStateHolder cameraShakeStateHolder;

    private float r_RealShakeIntensity
    {
        get => cameraShakeStateHolder.RealShakeIntensity;
        set => cameraShakeStateHolder.RealShakeIntensity = value;
    }
    
    private EHFollowCamera r_CameraActor
    {
        get => cameraShakeStateHolder.CameraActor;
        set => cameraShakeStateHolder.CameraActor = value;
    }

    #region override methods

    protected override EffectStateHolder CreateNewEffectSaveState()
    {
        return new CameraShakeStateHolder();
    }

    protected override void Awake()
    {
        base.Awake();
        cameraShakeStateHolder = EffectSaveState as CameraShakeStateHolder;
    }

    public override void OnBeginEffect()
    {
        base.OnBeginEffect();
        r_RealShakeIntensity = ShakeIntensity;
    }

    public override void InitializeEffect(EHEffectManagerComponent EffectManagerComponent)
    {
        base.InitializeEffect(EffectManagerComponent);
        DurationType = EEffectDuration.Duration;
        r_CameraActor = (EHFollowCamera) EffectManagerComponent.GetAssociatedActor();
        EffectType = EEffectType.CameraShake;
    }

    public override void TickEffect()
    {
        base.TickEffect();
        // Random from the effect's frame count, so a replay shakes the camera exactly the same way
        float X = EHRandom.HashRange(r_FramesPassed * 2, -1f, 1f);
        float Y = EHRandom.HashRange(r_FramesPassed * 2 + 1, -1f, 1f);
        FVector2 Offset = new FVector2(X, Y) * ShakeIntensity;
        r_RealShakeIntensity -= EHTime.DeltaTime * CameraShakeDecay;
        r_CameraActor.SetLocalCameraOffset(Offset);
    }

    public override void OnEndEffect()
    {
        base.OnEndEffect();
        r_CameraActor.SetLocalCameraOffset(FVector2.Zero);
    }

    #region rollback state
    protected override System.Type BinaryStateType => typeof(CameraShakeStateHolder);

    protected override void WriteStateFields(EHStateWriter Writer)
    {
        base.WriteStateFields(Writer);
        Writer.Write(cameraShakeStateHolder.RealShakeIntensity, "RealShakeIntensity");
        Writer.WriteRef(cameraShakeStateHolder.CameraActor, "CameraActor");
    }

    protected override void ReadStateFields(EHStateReader Reader)
    {
        base.ReadStateFields(Reader);
        cameraShakeStateHolder.RealShakeIntensity = Reader.ReadFloat();
        cameraShakeStateHolder.CameraActor = Reader.ReadRef<EHFollowCamera>();
    }
    #endregion rollback state

    // Legacy holder path. Not used while UsesBinaryState is true; removed when the migration is finished
    public override void LoadStateHolder(EHStateHolder ReloadState)
    {
        base.LoadStateHolder(ReloadState);
        cameraShakeStateHolder = ReloadState as CameraShakeStateHolder;
    }

    #endregion override methods
}

}
