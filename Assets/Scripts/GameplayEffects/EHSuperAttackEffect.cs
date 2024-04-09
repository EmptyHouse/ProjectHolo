
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo;
using EmptyHouseGames.ProjectHolo.UI;
using UnityEngine;

[CreateAssetMenu(menuName = "GameplayEffects/SuperAttack", fileName = "SuperAttack", order = 1)]
public class EHSuperAttackEffect : EHEffect
{
    private enum ESuperAttackStates
    {
        Intro,
        EndIntro,
        Complete,
    }
    [SerializeField]
    private int FramesForIntro;
    [SerializeField]
    private int FramesForEndIntro;
    [SerializeField] 
    private EHHitFX SuperFX;
    [SerializeField] 
    private FVector2 FXSpawnPoint;

    [SerializeField] 
    private float MaxZoomSize = .6f;

    [SerializeField]
    private FVector2 CameraOffset;

    [SerializeField] private AnimationCurve ZoomInCurve;
    [SerializeField] private AnimationCurve ZoomOutCurve;
    [SerializeField] private EHBaseProjectile ProjectileToLaunch;

    private float CachedZoomSize;
    private FVector2 CachedCameraPosition;
    private ESuperAttackStates CurrentState;
    private int TimeThatHasPassed;
    private EHFollowCamera CachedCamera;
    private EHPlayableCharacter CachedActorTarget;
    private List<EHActor> ActorsToFreeze;
    private EHCinematicUI CinematicUI;
    
    #region override methods

    public override void InitializeEffect(EHEffectManagerComponent EffectManagerComponent)
    {
        base.InitializeEffect(EffectManagerComponent);
        EffectType = EEffectType.Super;
    }

    public override void OnBeginEffect()
    {
        base.OnBeginEffect();
        TimeThatHasPassed = 0;
        EHLocalGameMode GameMode = (EHLocalGameMode)EHGameInstance.Instance.GameMode;
        CurrentState = ESuperAttackStates.Intro;
        CachedCamera = GameMode.MainGameCamera;
        CachedCamera.enabled = false;
        CachedCameraPosition = CachedCamera.r_Position;
        CachedZoomSize = CachedCamera.r_ZoomValue;
        CachedActorTarget = (EHPlayableCharacter)EffectManagerComponent.GetAssociatedActor();
        ActorsToFreeze = GameMode.GetAllSpawnedActors();
        CinematicUI = ((EHGameHUD) EHGameInstance.Instance.GameHUD).GetCinematicUI();
        CinematicUI.SetState(EHCinematicUI.ECinematicState.Intro);
        foreach (EHActor Actor in ActorsToFreeze)
        {
            if(Actor != CachedActorTarget) Actor.SetActorTimeScale(0);
        }
    }

    public override void OnEndEffect()
    {
        base.OnEndEffect();
        CachedCamera.enabled = true;
        CachedCamera.r_ZoomValue = CachedZoomSize;
        foreach (EHActor Actor in ActorsToFreeze)
        {
            if (Actor)
            {
                if (Actor.EffectManagerComponent)
                {
                    if (Actor.EffectManagerComponent.GetFirstEffectOfType(EEffectType.HitFreeze))
                    {
                        continue;
                    }
                }
            }

            Actor.SetActorTimeScale(1);
        }
    }

    public override void TickEffect()
    {
        base.TickEffect();
        AnimationCurve ZoomCurve = null;
        FVector2 StartPoint = FVector2.Zero;
        FVector2 EndPoint = FVector2.Zero;
        float StartZoom = 0;
        float EndZoom = 0;
        int MaxFrames = 0;
        switch (CurrentState)
        {
            case ESuperAttackStates.Intro:
                ZoomCurve = ZoomInCurve;
                StartPoint = CachedCameraPosition;
                EndPoint = CachedActorTarget.r_Position + CameraOffset;
                StartZoom = CachedZoomSize;
                EndZoom = MaxZoomSize;
                MaxFrames = FramesForIntro;
                if (TimeThatHasPassed >= FramesForIntro)
                {
                    CurrentState = ESuperAttackStates.EndIntro;
                    CinematicUI.SetState(EHCinematicUI.ECinematicState.Outro);
                    FVector2 NewFXSpawn = CachedActorTarget.r_Position +
                                            new FVector2(Mathf.Sign(CachedActorTarget.r_Scale.X) * this.FXSpawnPoint.X, this.FXSpawnPoint.Y);
                    EHHitFX SpawnedFX = CachedActorTarget.SpawnActor(SuperFX, NewFXSpawn);
                    SpawnedFX.StartHitFX(EHitFXType.SuperEffect);
                    if (ProjectileToLaunch)
                    {
                        EHBaseProjectile Projectile = CachedActorTarget.SpawnActor(ProjectileToLaunch, CachedActorTarget.r_Position);
                        Projectile.SetOwningActor(CachedActorTarget);
                        Projectile.OnLaunchProjectile(FVector2.Zero);
                    }
                }
                break;
            case ESuperAttackStates.EndIntro:
                ZoomCurve = ZoomOutCurve;
                StartPoint = CachedActorTarget.r_Position + CameraOffset;
                EndPoint = CachedCameraPosition;
                StartZoom = MaxZoomSize;
                EndZoom = CachedZoomSize;
                MaxFrames = FramesForEndIntro;
                if (TimeThatHasPassed >= FramesForEndIntro)
                {
                    CurrentState = ESuperAttackStates.Complete;
                }
                break;
            case ESuperAttackStates.Complete:
                r_ReadyToRemove = true;
                return;
        }
        float Evaluate = ZoomCurve.Evaluate((float)TimeThatHasPassed/FramesForIntro);
        FVector2 CameraPosition = Vector2.Lerp(StartPoint, EndPoint, Evaluate);
        float ZoomValue = Mathf.Lerp(StartZoom, EndZoom, Evaluate);
        CachedCamera.r_Position = CameraPosition;
        CachedCamera.r_ZoomValue = ZoomValue;
        if (TimeThatHasPassed >= MaxFrames)
        {
            TimeThatHasPassed = 0;
        }
        else
        {
            TimeThatHasPassed++;
        }
        CinematicUI.UpdateCinematic();
    }
    #endregion
}
