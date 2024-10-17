using System;
using EmptyHouseGames.ProjectHolo;
using UnityEngine;

[Serializable]
public struct FTridentSpeedData
{
    public int FramesHeld;
    public float SpeedScale;
    public FHitData HitData;
}

public class EHGuraTrident : EHBaseProjectile, ITickable
{
    private class GuraTridentStateHolder : SpawnableStateHolder
    {
        public int TimeRemainingBeforeLaunch;
        public bool IsLaunched;
        public int ActiveFrames;
        public bool WasInitialized;
        public EHGawrGura OwningGuraCharacter;
    }
    
    [SerializeField] private SpriteRenderer OutlineSpriteRenderer;
    // This trident should only be owned by gura, but can be made more generic in the future if needed
    [SerializeField] private TrailRenderer TridentTrail;
    [SerializeField] private FTridentSpeedData[] SpeedData;
    private EHPlayableCharacter CachedOpponent;
    [SerializeField] private float FollowSpeed = .02f;
    [SerializeField] private GameObject HitboxContainer;
    [SerializeField] private int MinimumTimeBeforeLaunch = 10;

    #region replicated values
    private GuraTridentStateHolder guraTridentStateHolder;

    private EHGawrGura r_OwningGuraCharacter
    {
        get => guraTridentStateHolder.OwningGuraCharacter;
        set => guraTridentStateHolder.OwningGuraCharacter = value;
    }

    private int r_TimeRemainingBeforeLaunch
    {
        get => guraTridentStateHolder.TimeRemainingBeforeLaunch;
        set => guraTridentStateHolder.TimeRemainingBeforeLaunch = value;
    }

    private bool r_IsLaunched
    {
        get => guraTridentStateHolder.IsLaunched;
        set => guraTridentStateHolder.IsLaunched = value;
    }

    private int r_ActiveFrames
    {
        get => guraTridentStateHolder.ActiveFrames;
        set => guraTridentStateHolder.ActiveFrames = value;
    }

    private bool r_WasInitialized
    {
        get => guraTridentStateHolder.WasInitialized;
        set => guraTridentStateHolder.WasInitialized = value;
    }
    #endregion
    private readonly int OutlinePropertyId = Shader.PropertyToID("_OutlineColor");
    

    #region override functions

    protected override void Awake()
    {
        base.Awake();
        guraTridentStateHolder = actorStateHolder as GuraTridentStateHolder;
    }

    protected override SceneComponentState InitializeActorStateHolder()
    {
        return new GuraTridentStateHolder();
    }

    public void Tick()
    {
        if (r_TimeRemainingBeforeLaunch > 0)
        {
            r_TimeRemainingBeforeLaunch--;
            if (r_TimeRemainingBeforeLaunch == 0)
            {
                if (!r_IsLaunched && !r_OwningGuraCharacter.CharacterInputComponent.IsButtonHeld(EHBaseController.EButtonInput.Special))
                {
                    ReleaseGuraTrident();
                    
                }
                else if (r_OwningGuraCharacter)
                {
                    r_WasInitialized = true;
                    r_OwningGuraCharacter.CharacterInputComponent.OnButtonInputPressed += OnSpecialInputReleasedButton;
                    r_OwningGuraCharacter.CharacterDamageComponent.r_OnCharacterWasHit += OnCharacterHitEvent;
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

        if (!r_IsLaunched && CachedOpponent)
        {
            float OutlineOpacity = Mathf.Abs(Mathf.Sin(.05f * r_ActiveFrames));

            Color col = OutlineSpriteRenderer.material.GetColor(OutlinePropertyId);
            col.a = OutlineOpacity;
            OutlineSpriteRenderer.material.SetColor(OutlinePropertyId, col);
            FVector2 CurrentRight = transform.right;
            FVector2 DesiredRight = (CachedOpponent.GetActorCenterPoint() - r_Position).SafeNormalized;
            transform.right = FVector2.Lerp(CurrentRight, DesiredRight, FollowSpeed);
        }
        r_ActiveFrames++;
    }

    public override void OnSpawned()
    {
        base.OnSpawned();
        ActorPhysics.r_Velocity = FVector2.Zero;
        r_IsLaunched = false;
        ActorPhysics.r_UseGravity = false;
        TridentTrail.gameObject.SetActive(false);
        r_ActiveFrames = 0;
        r_OwningGuraCharacter = (EHGawrGura) GetOwner();
        SpriteComponent.color = Color.white;
        r_TimeRemainingBeforeLaunch = MinimumTimeBeforeLaunch;
        
        // Get the opponent character
        CachedOpponent = r_OwningGuraCharacter.CachedOpponent;
        OutlineSpriteRenderer.gameObject.SetActive(true);
        

        HitboxContainer.SetActive(false);
        
    }

    public override void OnDespawned()
    {
        base.OnDespawned();
        if (r_WasInitialized && r_OwningGuraCharacter)
        {
            r_WasInitialized = false;
            r_OwningGuraCharacter.CharacterInputComponent.OnButtonInputPressed -= OnSpecialInputReleasedButton;
            r_OwningGuraCharacter.CharacterDamageComponent.r_OnCharacterWasHit -= OnCharacterHitEvent;
        }
        CachedOpponent = null;
    }

    private void OnSpecialInputReleasedButton(EHBaseController.EButtonInput ButtonInput, bool WasPressed)
    {
        if (r_IsLaunched || WasPressed) return;
        if (ButtonInput != EHBaseController.EButtonInput.Special) return;
        ReleaseGuraTrident();
    }

    private void ReleaseGuraTrident()
    {
        TridentTrail.gameObject.SetActive(true);
        OutlineSpriteRenderer.gameObject.SetActive(false);
        HitboxContainer.SetActive(true);
        TridentTrail.Clear();
        ActorPhysics.r_Velocity = transform.right * LaunchSpeed;
        SetSpeedFromFramesHeld();
        r_IsLaunched = true;
        SpriteComponent.transform.localPosition = FVector2.Zero;
        AudioActorComponent.PlayAudioClipById("trirelease");
        FVector2 Right = transform.right;
        EHHitFX TridentFX = SpawnActor(EHGameInstance.Instance.VisualFX, r_Position + Right * 2f);
        TridentFX.StartHitFX(EHitFXType.GuraSplash);
        TridentFX.transform.right = transform.right;
    }

    private void OnCharacterHitEvent(FHitData HitData)
    {
        if (r_IsLaunched) return;
        ActorPhysics.r_Velocity = FVector2.Up * 10;
        SpriteComponent.color = Color.gray;
        ActorPhysics.r_UseGravity = true;
        r_IsLaunched = true;
        SpriteComponent.transform.localPosition = FVector2.Zero;
        OutlineSpriteRenderer.gameObject.SetActive(false);
    }

    public override void SetOwner(EHActor OwningActor)
    {
        base.SetOwner(OwningActor);
        if (r_OwningGuraCharacter)
        {
            r_OwningGuraCharacter.GuraTrident = this;
            if (OwningActor)
            {
                r_OwningGuraCharacter.GuraTrident = null;
                r_OwningGuraCharacter = null;
            }
        }
        r_OwningGuraCharacter = (EHGawrGura) OwningActor;
    }

    public override void OnLaunchProjectile(FVector2 LaunchDirection)
    {
        transform.right = LaunchDirection;
        
    }

    public void SetSpeedFromFramesHeld()
    {
        foreach (FTridentSpeedData Data in SpeedData)
        {
            if (r_ActiveFrames >= Data.FramesHeld)
            {
                ActorPhysics.r_Velocity *= Data.SpeedScale;
                CachedAttackComponent.SetDefaultHitData(Data.HitData);
                return;
            }
        }
    }

    public override float GetActorAttackDirection()
    {
        return transform.right.x;
    }

    public override void LoadStateHolder(EHStateHolder ReloadedState)
    {
        base.LoadStateHolder(ReloadedState);
        guraTridentStateHolder = ReloadedState as GuraTridentStateHolder;
    }

    #endregion override functions
}
