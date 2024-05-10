using System;
using System.Collections;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo;
using UnityEngine;
using UnityEngine.Serialization;
using Random = System.Random;

[Serializable]
public struct FTridentSpeedData
{
    public int FramesHeld;
    public float SpeedScale;
    public FHitData HitData;
}

public class EHGuraTrident : EHBaseProjectile, ITickable
{
    private const int HistoryTrackingDelay = 8;
    public int TimesRedirected { get; private set; }

    [SerializeField] private SpriteRenderer OutlineSpriteRenderer;
    // This trident should only be owned by gura, but can be made more generic in the future if needed
    protected EHGawrGura OwningGuraCharacter;
    [FormerlySerializedAs("TridenTrail")] [SerializeField]
    private TrailRenderer TridentTrail;
    [SerializeField]
    private FTridentSpeedData[] SpeedData;
    private EHPlayableCharacter CachedOpponent;
    [SerializeField] private float FollowSpeed = .02f;
    private FVector2[] OpponentPositionHistory = new FVector2[HistoryTrackingDelay];
    [SerializeField] private GameObject HitboxContainer;
    private bool IsLaunched;
    private int CurrentHistoryTrackingIndex;
    private int ActiveFrames = 0;
    private readonly int OutlinePropertyId = Shader.PropertyToID("_OutlineColor");
    

    #region override functions

    public void Tick()
    {
        EHLocalGameMode GameMode = GetGameMode<EHLocalGameMode>();
        float MinX = GameMode.GameWorldSettings.MinBounds;
        float MaxX = GameMode.GameWorldSettings.MaxBounds;
        if (r_Position.X > MaxX + DespawnBounds || r_Position.X < MinX - DespawnBounds || r_Position.Y < -DespawnBounds)
        {
            EHGameInstance.Instance.SpawnPoolManager.DespawnObject(this);
        }

        if (!IsLaunched && CachedOpponent)
        {
            float OutlineOpacity = Mathf.Abs(Mathf.Sin(.05f * ActiveFrames));

            Color col = OutlineSpriteRenderer.material.GetColor(OutlinePropertyId);
            col.a = OutlineOpacity;
            OutlineSpriteRenderer.material.SetColor(OutlinePropertyId, col);
            FVector2 CurrentRight = transform.right;
            FVector2 DesiredRight = (CachedOpponent.GetActorCenterPoint() - r_Position).SafeNormalized;
            transform.right = FVector2.Lerp(CurrentRight, DesiredRight, FollowSpeed);
        }
        ActiveFrames++;

        // if (!IsLaunched && CachedOpponent)
        // {
        //     int PreviousIndex = EHMath.Mod(CurrentHistoryTrackingIndex - 1, HistoryTrackingDelay);
        //     int CurrentIndex = EHMath.Mod(CurrentHistoryTrackingIndex++, HistoryTrackingDelay);
        //     OpponentPositionHistory[PreviousIndex] = CachedOpponent.GetActorCenterPoint();
        //     FVector2 RightPosition = OpponentPositionHistory[CurrentIndex] - r_Position;
        //     transform.right = RightPosition;
        // }
    }

    public override void OnSpawned()
    {
        base.OnSpawned();
        ActorPhysics.Velocity = FVector2.Zero;
        IsLaunched = false;
        ActorPhysics.UseGravity = false;
        TridentTrail.gameObject.SetActive(false);
        TimesRedirected = 0;
        OwningGuraCharacter = (EHGawrGura) GetOwner();
        CurrentHistoryTrackingIndex = 0;
        SpriteComponent.color = Color.white;
        
        // Get the opponent character
        CachedOpponent = OwningGuraCharacter.CachedOpponent;
        OutlineSpriteRenderer.gameObject.SetActive(true);
        if (OwningGuraCharacter)
        {
            OwningGuraCharacter.CharacterInputComponent.OnButtonInputPressed += OnSpecialInputReleasedButton;
            OwningGuraCharacter.CharacterDamageComponent.OnCharacterWasHit += OnCharacterHitEvent;
        }

        HitboxContainer.SetActive(false);
        
        InitializeOriginalTargetArray();
        
        if (!OwningGuraCharacter.CharacterInputComponent.IsButtonHeld(EHBaseController.EButtonInput.Special))
        {
            ReleaseGuraTrident();
        }
        
    }

    private void InitializeOriginalTargetArray()
    {
        FVector2 OpponentPosition = CachedOpponent.GetActorCenterPoint();
        FVector2 OriginalRight = CachedOpponent.GetActorCenterPoint() - r_Position;
        for (int i = 0; i < OpponentPositionHistory.Length; ++i)
        {
            OpponentPositionHistory[i] = OpponentPosition;
        }

        transform.right = OriginalRight;
    }

    public override void OnDespawned()
    {
        base.OnDespawned();
        if (OwningGuraCharacter)
        {
            OwningGuraCharacter.CharacterInputComponent.OnButtonInputPressed -= OnSpecialInputReleasedButton;
            OwningGuraCharacter.CharacterDamageComponent.OnCharacterWasHit -= OnCharacterHitEvent;
        }
        CachedOpponent = null;
    }

    private void OnSpecialInputReleasedButton(EHBaseController.EButtonInput ButtonInput, bool WasPressed)
    {
        if (IsLaunched || WasPressed) return;
        if (ButtonInput != EHBaseController.EButtonInput.Special) return;
        ReleaseGuraTrident();
    }

    private void ReleaseGuraTrident()
    {
        TridentTrail.gameObject.SetActive(true);
        OutlineSpriteRenderer.gameObject.SetActive(false);
        HitboxContainer.SetActive(true);
        TridentTrail.Clear();
        ActorPhysics.Velocity = transform.right * LaunchSpeed;
        IsLaunched = true;
        SpriteComponent.transform.localPosition = FVector2.Zero;
    }

    private void OnCharacterHitEvent(FHitData HitData)
    {
        if (IsLaunched) return;
        ActorPhysics.Velocity = FVector2.Up * 10;
        SpriteComponent.color = Color.gray;
        ActorPhysics.UseGravity = true;
        IsLaunched = true;
        SpriteComponent.transform.localPosition = FVector2.Zero;
        OutlineSpriteRenderer.gameObject.SetActive(false);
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

    public override void SetOwner(EHActor OwningActor)
    {
        base.SetOwner(OwningActor);
        if (OwningGuraCharacter)
        {
            OwningGuraCharacter.GuraTrident = this;
            if (OwningActor)
            {
                OwningGuraCharacter.GuraTrident = null;
                OwningGuraCharacter = null;
            }
        }
        OwningGuraCharacter = (EHGawrGura) OwningActor;
    }

    public override void OnLaunchProjectile(FVector2 LaunchDirection)
    {
        //base.OnLaunchProjectile(LaunchDirection);
        
        //SetSpeedFromFramesHeld(OwningGuraCharacter.TridentChargeStartFrame);
    }

    public void SetSpeedFromFramesHeld(int StartFrame)
    {
        int DeltaFrame = GetGameState<EHGameState>().CurrentFrame - StartFrame;
        foreach (FTridentSpeedData Data in SpeedData)
        {
            if (DeltaFrame >= Data.FramesHeld)
            {
                ActorPhysics.Velocity *= Data.SpeedScale;
                CachedAttackComponent.SetDefaultHitData(Data.HitData);
                return;
            }
        }
    }
    #endregion override functions
}
