using System.Collections;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo;
using UnityEngine;

[CreateAssetMenu(fileName = "KiaraFireUpperCut", menuName = "GameplayEffects/KiaraFireUpperCut", order = 1)]
public class EHKiaraChargeUppercut : EHEffect
{
    [SerializeField] private FVector2 DefaultLaunchSpeed;
    [SerializeField] private AnimationCurve VerticalSpeedCurve;

    
    private EHStateMachine CachedActorStateMachine;
    private EHPhysics2D CachedActorPhysics;

    public override void InitializeEffect(EHEffectManagerComponent EffectManagerComponent)
    {
        base.InitializeEffect(EffectManagerComponent);
        CachedActorStateMachine = EffectManagerComponent.GetAssociatedActor().ActorStateMachine;
        CachedActorPhysics = EffectManagerComponent.GetAssociatedActor().ActorPhysics;
    }

    public override void OnBeginEffect()
    {
        base.OnBeginEffect();
        CachedActorStateMachine.OnStateChangedDel += OnStateChangedEvent;
        float DirectionScale = Mathf.Sign(CachedActorPhysics.GetActorLocalScale().X);
        CachedActorPhysics.r_Velocity = new FVector2(DirectionScale * DefaultLaunchSpeed.X, DefaultLaunchSpeed.Y);
    }

    public override void OnEndEffect()
    {
        base.OnEndEffect();
        CachedActorStateMachine.OnStateChangedDel -= OnStateChangedEvent;
        CachedActorStateMachine = null;
    }

    private void OnStateChangedEvent(int StateId)
    {
        r_ReadyToRemove = true;
    }
}
