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
    private readonly int Anim_GuraCanThrow = Animator.StringToHash("CanThrowTrident");
    public int TimesRedirected { get; private set; }
    [SerializeField] private SpriteRenderer OutlineSpriteRenderer;
    // This trident should only be owned by gura, but can be made more generic in the future if needed
    protected EHGawrGura OwningGuraCharacter;
    [SerializeField] private TrailRenderer TridentTrail;
    [SerializeField] private FTridentSpeedData[] SpeedData;
    private EHPlayableCharacter CachedOpponent;
    [SerializeField] private float FollowSpeed = .02f;
    [SerializeField] private GameObject HitboxContainer;
    [SerializeField] private int MinimumTimeBeforeLaunch = 10;
    private int TimeRemainingBeforeLaunch;
    private bool IsLaunched;
    private int ActiveFrames = 0;
    private bool WasInitialized = false;
    private readonly int OutlinePropertyId = Shader.PropertyToID("_OutlineColor");
    

    #region override functions

    public void Tick()
    {
        if (TimeRemainingBeforeLaunch > 0)
        {
            TimeRemainingBeforeLaunch--;
            if (TimeRemainingBeforeLaunch == 0)
            {
                if (!IsLaunched && !OwningGuraCharacter.CharacterInputComponent.IsButtonHeld(EHBaseController.EButtonInput.Special))
                {
                    ReleaseGuraTrident();
                }
                else if (OwningGuraCharacter)
                {
                    WasInitialized = true;
                    OwningGuraCharacter.CharacterInputComponent.OnButtonInputPressed += OnSpecialInputReleasedButton;
                    OwningGuraCharacter.CharacterDamageComponent.OnCharacterWasHit += OnCharacterHitEvent;
                }
            }
            return;
        }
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
    }

    public override void OnSpawned()
    {
        base.OnSpawned();
        ActorPhysics.Velocity = FVector2.Zero;
        IsLaunched = false;
        ActorPhysics.UseGravity = false;
        TridentTrail.gameObject.SetActive(false);
        TimesRedirected = 0;
        ActiveFrames = 0;
        OwningGuraCharacter = (EHGawrGura) GetOwner();
        SpriteComponent.color = Color.white;
        TimeRemainingBeforeLaunch = MinimumTimeBeforeLaunch;
        
        // Get the opponent character
        CachedOpponent = OwningGuraCharacter.CachedOpponent;
        OutlineSpriteRenderer.gameObject.SetActive(true);
        

        HitboxContainer.SetActive(false);
        
    }

    public override void OnDespawned()
    {
        base.OnDespawned();
        if (WasInitialized && OwningGuraCharacter)
        {
            WasInitialized = false;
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
        SetSpeedFromFramesHeld();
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
        transform.right = LaunchDirection;
        
    }

    public void SetSpeedFromFramesHeld()
    {
        foreach (FTridentSpeedData Data in SpeedData)
        {
            if (ActiveFrames >= Data.FramesHeld)
            {
                ActorPhysics.Velocity *= Data.SpeedScale;
                CachedAttackComponent.SetDefaultHitData(Data.HitData);
                return;
            }
        }
    }

    public override float GetActorAttackDirection()
    {
        return transform.right.x;
    }

    #endregion override functions
}
