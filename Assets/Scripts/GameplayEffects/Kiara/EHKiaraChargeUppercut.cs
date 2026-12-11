using EmptyHouseGames.ProjectHolo.Animation;
using EmptyHouseGames.ProjectHolo.CharacterComponent;
using EmptyHouseGames.ProjectHolo.Physics;
using UnityEngine;
using EmptyHouseGames.ProjectHolo.Network;

namespace EmptyHouseGames.ProjectHolo.GameplayEffects
{
    [CreateAssetMenu(fileName = "KiaraFireUpperCut", menuName = "GameplayEffects/KiaraFireUpperCut", order = 1)]
public class EHKiaraChargeUppercut : EHEffect
{
    [SerializeField] private FVector2 DefaultLaunchSpeed;
    [SerializeField] private AnimationCurve VerticalSpeedCurve;

    private class KiaraChargeUppercutStateHolder : EffectStateHolder
    {
        public EHStateMachine CachedActorStateMachine;
        public EHPhysics2D CachedActorPhysics;
    }

    private KiaraChargeUppercutStateHolder kiaraChargeUppercutStateHolder;

    private EHStateMachine r_CachedActorStateMachine
    {
        get => kiaraChargeUppercutStateHolder.CachedActorStateMachine;
        set => kiaraChargeUppercutStateHolder.CachedActorStateMachine = value;
    }

    private EHPhysics2D r_CachedActorPhysics
    {
        get => kiaraChargeUppercutStateHolder.CachedActorPhysics;
        set => kiaraChargeUppercutStateHolder.CachedActorPhysics = value;
    }

    protected override void Awake()
    {
        base.Awake();
        kiaraChargeUppercutStateHolder = EffectSaveState as KiaraChargeUppercutStateHolder;
    }

    protected override EffectStateHolder CreateNewEffectSaveState()
    {
        return new KiaraChargeUppercutStateHolder();
    }

    public override void InitializeEffect(EHEffectManagerComponent EffectManagerComponent)
    {
        base.InitializeEffect(EffectManagerComponent);
        r_CachedActorStateMachine = EffectManagerComponent.GetAssociatedActor().ActorStateMachine;
        r_CachedActorPhysics = EffectManagerComponent.GetAssociatedActor().ActorPhysics;
    }

    public override void OnBeginEffect()
    {
        base.OnBeginEffect();
        r_CachedActorStateMachine.OnStateChangedDel += OnStateChangedEvent;
        float DirectionScale = Mathf.Sign(r_CachedActorPhysics.GetActorLocalScale().X);
        r_CachedActorPhysics.r_Velocity = new FVector2(DirectionScale * DefaultLaunchSpeed.X, DefaultLaunchSpeed.Y);
    }

    public override void OnEndEffect()
    {
        base.OnEndEffect();
        r_CachedActorStateMachine.OnStateChangedDel -= OnStateChangedEvent;
        r_CachedActorStateMachine = null;
    }

    private void OnStateChangedEvent(int StateId)
    {
        r_ReadyToRemove = true;
    }

    #region rollback state
    protected override System.Type BinaryStateType => typeof(KiaraChargeUppercutStateHolder);

    protected override void WriteStateFields(EHStateWriter Writer)
    {
        base.WriteStateFields(Writer);
        Writer.WriteRef(kiaraChargeUppercutStateHolder.CachedActorStateMachine, "CachedActorStateMachine");
        Writer.WriteRef(kiaraChargeUppercutStateHolder.CachedActorPhysics, "CachedActorPhysics");
    }

    protected override void ReadStateFields(EHStateReader Reader)
    {
        base.ReadStateFields(Reader);
        kiaraChargeUppercutStateHolder.CachedActorStateMachine = Reader.ReadRef<EHStateMachine>();
        kiaraChargeUppercutStateHolder.CachedActorPhysics = Reader.ReadRef<EHPhysics2D>();
    }
    #endregion rollback state

    // Legacy holder path. Not used while UsesBinaryState is true; removed when the migration is finished
    public override void LoadStateHolder(EHStateHolder ReloadState)
    {
        base.LoadStateHolder(ReloadState);
        kiaraChargeUppercutStateHolder = ReloadState as KiaraChargeUppercutStateHolder;
    }
}
}

