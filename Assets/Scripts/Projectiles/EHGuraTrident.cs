using System.Collections;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo;
using UnityEngine;

public class EHGuraTrident : EHBaseProjectile, ITickable
{
    [SerializeField]
    private int MaxRedirects = 1;
    public int TimesRedirected { get; private set; }
    // This trident should only be owned by gura, but can be made more generic in the future if needed
    protected EHGawrGura OwningGuraCharacter;
    [SerializeField]
    private TrailRenderer TridenTrail;

    #region override functions

    public void Tick()
    {
        if (!IsSpawned) return;// we should remove this from tick instead in the future
        
        EHLocalGameMode GameMode = GetGameMode<EHLocalGameMode>();
        FRect2D CameraBounds = GameMode.MainGameCamera.GetCameraBounds();
        if (CameraBounds.IsPointInsideRect(r_Position))
        {
            return;
        }
        EHGameInstance.Instance.SpawnPoolManager.DespawnObject(this);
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

    public override void OnLaunchProjectile(FVector2 LauchDirection)
    {
        base.OnLaunchProjectile(LauchDirection);
        TridenTrail.Clear();
    }

    #endregion override functions

    
}
