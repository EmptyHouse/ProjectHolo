using System;
using System.Collections;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo;
using UnityEngine;
using UnityEngine.Serialization;

[Serializable]
public struct FTridentSpeedData
{
    public int FramesHeld;
    public float SpeedScale;
    public FHitData HitData;
}

public class EHGuraTrident : EHBaseProjectile, ITickable
{
    [SerializeField]
    private int MaxRedirects = 1;
    public int TimesRedirected { get; private set; }
    // This trident should only be owned by gura, but can be made more generic in the future if needed
    protected EHGawrGura OwningGuraCharacter;
    [FormerlySerializedAs("TridenTrail")] [SerializeField]
    private TrailRenderer TridentTrail;
    [SerializeField]
    private FTridentSpeedData[] SpeedData;

    #region override functions

    public void Tick()
    {
        EHLocalGameMode GameMode = GetGameMode<EHLocalGameMode>();
        float MinX = GameMode.GameWorldSettings.MinBounds;
        float MaxX = GameMode.GameWorldSettings.MaxBounds;
        if (r_Position.X > MaxX + DespawnBounds || r_Position.X < MinX - DespawnBounds)
        {
            EHGameInstance.Instance.SpawnPoolManager.DespawnObject(this);
        }
    }

    public override void OnSpawned()
    {
        base.OnSpawned();
        TimesRedirected = 0;
    }

    public void RedirectTrident()
    {
        // if (TimesRedirected >= MaxRedirects)
        // {
        //     return;
        // }
        //
        // EHGameState GameState = GetGameState<EHGameState>();
        //
        // EHBaseController OpponentController = GameState.GetOpponentController(OwningGuraCharacter.CharacterController);
        // if (OpponentController)
        // {
        //     EHPlayableCharacter OpponentCharacter = OpponentController.PossessedCharacter;
        //     if (OpponentCharacter)
        //     {
        //         FVector2 TargetPosition = OpponentCharacter.BoxCollider2D.GetCenterPosition();
        //         FVector2 TargetVector = TargetPosition - r_Position;
        //         r_ZRotation = Mathf.Atan2(TargetVector.Y, TargetVector.X) * Mathf.Rad2Deg;
        //         CachedPhysics.Velocity = LaunchSpeed * FVector2.FromRadians(Mathf.Deg2Rad * r_ZRotation);
        //         ++TimesRedirected;
        //     }
        // }
    }

    public override void OnDespawned()
    {
        base.OnDespawned();
        OwningGuraCharacter.GuraTrident = null;
        OwningGuraCharacter = null;
    }

    public override void SetOwningActor(EHActor OwningActor)
    {
        base.SetOwningActor(OwningActor);
        OwningGuraCharacter = (EHGawrGura) OwningActor;
        OwningGuraCharacter.GuraTrident = this;
    }

    public override void OnLaunchProjectile(FVector2 LaunchDirection)
    {
        base.OnLaunchProjectile(LaunchDirection);
        transform.right =  LaunchDirection;
        TridentTrail.Clear();
        SetSpeedFromFramesHeld(OwningGuraCharacter.TridentChargeStartFrame);
    }

    public void SetSpeedFromFramesHeld(int StartFrame)
    {
        int DeltaFrame = GetGameState<EHGameState>().CurrentFrame - StartFrame;
        foreach (FTridentSpeedData Data in SpeedData)
        {
            if (DeltaFrame >= Data.FramesHeld)
            {
                ActorPhysics.Velocity *= Data.SpeedScale;
                cachedAttackComponent.SetDefaultHitData(Data.HitData);
                return;
            }
        }
    }
    #endregion override functions
}
