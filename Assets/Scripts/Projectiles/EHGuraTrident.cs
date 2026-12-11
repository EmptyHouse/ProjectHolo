using System;
using UnityEngine;
using EmptyHouseGames.ProjectHolo.Network;

using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.Controllers;
using EmptyHouseGames.ProjectHolo.DataTables;
using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.SpecialFX;

namespace EmptyHouseGames.ProjectHolo.Projectiles
{
    [Serializable]
    public struct FTridentSpeedData
    {
        public int FramesHeld;
        public float SpeedScale;
        public FHitData HitData;
    }

    public class EHGuraTrident : EHBaseProjectile, ITickable
    {
        private class GuraTridentStateHolder : ActorStateHolder
        {
            public int TimeRemainingBeforeLaunch;
            public bool IsLaunched;
            public int ActiveFrames;
            public bool WasInitialized;
            public EHGawrGura OwningGuraCharacter;
            public bool TridentTrailActive;
            public bool OutlineActive;
            public EHPlayableCharacter CachedOpponent;
            public FVector2 TridentRight;
            public Color TridentColor;
        }
    
        [SerializeField] private SpriteRenderer OutlineSpriteRenderer;
        // This trident should only be owned by gura, but can be made more generic in the future if needed
        [SerializeField] private TrailRenderer TridentTrail;
        [SerializeField] private FTridentSpeedData[] SpeedData;

    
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
    
        private EHPlayableCharacter r_CachedOpponent
        {
            get => guraTridentStateHolder.CachedOpponent;
            set => guraTridentStateHolder.CachedOpponent = value;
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

        private bool r_TridentTrailActive
        {
            get => guraTridentStateHolder.TridentTrailActive;
            set
            {
                guraTridentStateHolder.TridentTrailActive = value;
                TridentTrail.gameObject.SetActive(value);
                HitboxContainer.SetActive(value);
            }
        }

        private bool r_OutlineActive
        {
            get => guraTridentStateHolder.OutlineActive;
            set
            {
                guraTridentStateHolder.OutlineActive = value;
                OutlineSpriteRenderer.gameObject.SetActive(value);
            }
        }

        private FVector2 r_TridentRight
        {
            get => guraTridentStateHolder.TridentRight;
            set
            {
                guraTridentStateHolder.TridentRight = value;
                transform.right = value;
            }
        }

        private Color r_TridentColor
        {
            get => guraTridentStateHolder.TridentColor;
            set
            {
                guraTridentStateHolder.TridentColor = value;
                SpriteComponent.color = value;
            } 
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

            if (!r_IsLaunched && r_CachedOpponent)
            {
                float OutlineOpacity = Mathf.Abs(Mathf.Sin(.05f * r_ActiveFrames));

                Color col = OutlineSpriteRenderer.material.GetColor(OutlinePropertyId);
                col.a = OutlineOpacity;
                OutlineSpriteRenderer.material.SetColor(OutlinePropertyId, col);
                FVector2 CurrentRight = r_TridentRight;
                FVector2 DesiredRight = (r_CachedOpponent.GetActorCenterPoint() - r_Position).SafeNormalized;
                r_TridentRight = FVector2.Lerp(CurrentRight, DesiredRight, FollowSpeed);
            }
            r_ActiveFrames++;
        }

        public override void OnSpawned()
        {
            base.OnSpawned();
            ActorPhysics.r_Velocity = FVector2.Zero;
            r_IsLaunched = false;
            ActorPhysics.r_UseGravity = false;
            r_TridentTrailActive = false;
            r_ActiveFrames = 0;
            r_OwningGuraCharacter = (EHGawrGura) GetOwner();
            r_TridentColor = Color.white;
            r_TimeRemainingBeforeLaunch = MinimumTimeBeforeLaunch;
        
            // Get the opponent character
            r_CachedOpponent = r_OwningGuraCharacter.CachedOpponent;
            r_OutlineActive = true;

        }

        public override void OnDespawned()
        {
            if (r_WasInitialized && r_OwningGuraCharacter)
            {
                r_WasInitialized = false;
                r_OwningGuraCharacter.CharacterInputComponent.OnButtonInputPressed -= OnSpecialInputReleasedButton;
                r_OwningGuraCharacter.CharacterDamageComponent.r_OnCharacterWasHit -= OnCharacterHitEvent;
            }
            r_CachedOpponent = null;
            base.OnDespawned();
        }

        private void OnSpecialInputReleasedButton(EHBaseController.EButtonInput ButtonInput, bool WasPressed)
        {
            if (r_IsLaunched || WasPressed) return;
            if (ButtonInput != EHBaseController.EButtonInput.Special) return;
            ReleaseGuraTrident();
        }

        private void ReleaseGuraTrident()
        {
            r_TridentTrailActive = true;
            r_OutlineActive = false;
            TridentTrail.Clear();
            ActorPhysics.r_Velocity = r_TridentRight * LaunchSpeed;
            SetSpeedFromFramesHeld();
            r_IsLaunched = true;
            AudioActorComponent.PlayAudioClipById("trirelease");
            FVector2 Right = r_TridentRight;
            EHHitFX TridentFX = SpawnActor(EHGameInstance.Instance.VisualFX, r_Position + Right * 2f);
            TridentFX.StartHitFX(EHitFXType.GuraSplash);
            FVector2 TridentRight = r_TridentRight;
            TridentFX.r_ZRotation = Mathf.Atan2(TridentRight.Y, TridentRight.X) * Mathf.Rad2Deg;
        }

        private void OnCharacterHitEvent(FHitData HitData)
        {
            if (r_IsLaunched) return;
            ActorPhysics.r_Velocity = FVector2.Up * 10;
            r_TridentColor = Color.gray;
            ActorPhysics.r_UseGravity = true;
            r_IsLaunched = true;
            r_OutlineActive = false;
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
            r_TridentRight = LaunchDirection;
        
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
            return r_TridentRight.X;
        }

        #region rollback state
        protected override System.Type BinaryStateType => typeof(GuraTridentStateHolder);

        protected override void WriteStateFields(EHStateWriter Writer)
        {
            base.WriteStateFields(Writer);
            Writer.Write(guraTridentStateHolder.TimeRemainingBeforeLaunch, "TimeRemainingBeforeLaunch");
            Writer.Write(guraTridentStateHolder.IsLaunched, "IsLaunched");
            Writer.Write(guraTridentStateHolder.ActiveFrames, "ActiveFrames");
            Writer.Write(guraTridentStateHolder.WasInitialized, "WasInitialized");
            Writer.WriteRef(guraTridentStateHolder.OwningGuraCharacter, "OwningGuraCharacter");
            Writer.Write(guraTridentStateHolder.TridentTrailActive, "TridentTrailActive");
            Writer.Write(guraTridentStateHolder.OutlineActive, "OutlineActive");
            Writer.WriteRef(guraTridentStateHolder.CachedOpponent, "CachedOpponent");
            Writer.Write(guraTridentStateHolder.TridentRight, "TridentRight");
            Writer.Write(guraTridentStateHolder.TridentColor, "TridentColor");
        }

        protected override void ReadStateFields(EHStateReader Reader)
        {
            base.ReadStateFields(Reader);
            guraTridentStateHolder.TimeRemainingBeforeLaunch = Reader.ReadInt();
            guraTridentStateHolder.IsLaunched = Reader.ReadBool();
            guraTridentStateHolder.ActiveFrames = Reader.ReadInt();
            guraTridentStateHolder.WasInitialized = Reader.ReadBool();
            guraTridentStateHolder.OwningGuraCharacter = Reader.ReadRef<EHGawrGura>();
            guraTridentStateHolder.TridentTrailActive = Reader.ReadBool();
            guraTridentStateHolder.OutlineActive = Reader.ReadBool();
            guraTridentStateHolder.CachedOpponent = Reader.ReadRef<EHPlayableCharacter>();
            guraTridentStateHolder.TridentRight = Reader.ReadVector2();
            guraTridentStateHolder.TridentColor = Reader.ReadColor();
        }

        protected override void ApplyLoadedState()
        {
            base.ApplyLoadedState();
            // Read from sceneComponentState: on the legacy path this runs before guraTridentStateHolder is reassigned
            if (!(sceneComponentState is GuraTridentStateHolder Loaded)) return;
            TridentTrail.gameObject.SetActive(Loaded.TridentTrailActive);
            HitboxContainer.SetActive(Loaded.TridentTrailActive);
            OutlineSpriteRenderer.gameObject.SetActive(Loaded.OutlineActive);
            transform.right = Loaded.TridentRight;
            SpriteComponent.color = Loaded.TridentColor;
        }
        #endregion rollback state

        // Legacy holder path. Not used while UsesBinaryState is true; removed when the migration is finished
        public override void LoadStateHolder(EHStateHolder ReloadedState)
        {
            base.LoadStateHolder(ReloadedState);
            guraTridentStateHolder = ReloadedState as GuraTridentStateHolder;
        }
        #endregion override functions
    }
}