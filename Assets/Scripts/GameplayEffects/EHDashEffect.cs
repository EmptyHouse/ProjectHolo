using System.Collections;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo;
using EmptyHouseGames.ProjectHolo.CharacterComponent;
using UnityEngine;

[CreateAssetMenu(menuName = "GameplayEffects/StandardEffects/DashEffect", fileName = "DashEffect", order = 1)]
public class EHDashEffect : EHEffect
{
    [SerializeField] private AnimationCurve DashCurve;
    [SerializeField] private float MaxDashSpeed;
    [SerializeField] private float MinDashSpeed;
    [SerializeField] private float LaunchSpeed;
    private float AdjustedMaxDashSpeed;
    private float AdjustedMinDashSpeed;
    private EHPhysics2D CachedPhysics;
    private int DashStateId;
    private EHStateMachine CachedStateMachine;
    private EHMovementComponent CachedMovement;
    
    #region override functions

    public override void InitializeEffect(EHEffectManagerComponent EffectManagerComponent)
    {
        base.InitializeEffect(EffectManagerComponent);
        DurationType = EEffectDuration.Duration;
        EffectType = EEffectType.Dash;
    }

    public override void OnBeginEffect()
    {
        base.OnBeginEffect();
        EHPlayableCharacter Character = (EHPlayableCharacter)EffectManagerComponent.GetAssociatedActor();
        CachedMovement = Character.MovementComponent;
        CachedMovement.SetMaxCustomSpeed(MaxDashSpeed);
        CachedStateMachine = Character.ActorStateMachine;
        CachedPhysics = Character.ActorPhysics;
        DashStateId = CachedStateMachine.GetCurrentAnimationId();
        AdjustedMaxDashSpeed = Mathf.Sign(Character.r_Scale.X) * MaxDashSpeed;
        AdjustedMinDashSpeed = Mathf.Sign(Character.r_Scale.X) * MinDashSpeed;
        CachedPhysics.Velocity = new FVector2(AdjustedMaxDashSpeed, LaunchSpeed);
        EffectManagerComponent.OnEffectAdded += OnEffectAddedEvent;
    }

    public override void TickEffect()
    {
        base.TickEffect();
        if (!CachedMovement.r_IsInAir || readyToRemove)
        {
            readyToRemove = true;
            return;
        }

        float LerpValue = DashCurve.Evaluate((float) FramesPassed / DurationFrames);
        float XVel = Mathf.Lerp(AdjustedMinDashSpeed, AdjustedMaxDashSpeed, LerpValue);
        CachedPhysics.Velocity = new FVector2(XVel, CachedPhysics.Velocity.Y);
    }

    public override void OnEndEffect()
    {
        base.OnEndEffect();
        EffectManagerComponent.OnEffectAdded -= OnEffectAddedEvent;
    }

    private void OnEffectAddedEvent(EEffectType EffectType)
    {
        if (EffectType == EEffectType.HitStun) readyToRemove = true;
    }

    #endregion
}
