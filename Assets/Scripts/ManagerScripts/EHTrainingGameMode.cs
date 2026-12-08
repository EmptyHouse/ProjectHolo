using EmptyHouseGames.ProjectHolo.Controllers;
using EmptyHouseGames.ProjectHolo.Training;
using EmptyHouseGames.ProjectHolo.World;
using UnityEngine;


namespace EmptyHouseGames.ProjectHolo.Managers
{
    public enum ETrainingTimeScale
    {
        Scale_1,
        Scale_2,
        Scale_4
    }
    
    public class EHTrainingGameMode : EHLocalGameMode
    {
        [SerializeField] private EHTrainingController TrainingController;
        [SerializeField] private EHPlayerControllerTraining TrainingPlayerController;
        [SerializeField] private bool DontOverrideTrainingController;
        private ETrainingTimeScale TimeScale;
        private int FrameTimeScale = 1;
        private int TrainingFramesPassed = 0;
        [SerializeField] private EHTrainingHitbox TrainingHitbox;
        [SerializeField] private EHTrainingCollider2D TrainingCollider;
        [SerializeField] private EHTrainingHitstunMeter TrainingHitstunMeter;

        private ESpawnRegion TrainingSpawnRegion;
        private bool IsSpawnFlipped;

        public override void InitializeGameMode(FWorldSettings WorldSettings)
        {
            base.InitializeGameMode(WorldSettings);
            EHGameUserSettings Settings = EHGameInstance.Instance.GetGameUserSettings();
            SetTrainingGameModeTimeScale(Settings.GetTrainingTimeScale());
            Settings.OnTrainingOptionsChanged += OnTrainingGameUserSettingsChanged;
        }

        public void SetTrainingSpawnRegion(ESpawnRegion Region)
        {
            this.TrainingSpawnRegion = Region;
        }

        public void FlipSpawnPositions()
        {
            IsSpawnFlipped = !IsSpawnFlipped;
        }

        public void OnDestroy()
        {
            if (EHGameInstance.Instance)
            {
                EHGameUserSettings Settings = EHGameInstance.Instance.GetGameUserSettings();
                if (Settings)
                {
                    Settings.OnTrainingOptionsChanged -= OnTrainingGameUserSettingsChanged;
                }
            }
        }

        protected override void Update()
        {
            ++TrainingFramesPassed;
            base.Update();
        }

        protected override void LoadFromMatchConfig(EHMatchConfig gameConfig, FWorldSettings WorldSettings)
        {
            if (!DontOverrideTrainingController)
            {
                if (EHGameInstance.Instance.Player1InputDevice == null && EHGameInstance.Instance.Player2InputDevice == null)
                {
                    gameConfig.PlayerConfigs[1].CharacterController = TrainingController;
                }
                else if (EHGameInstance.Instance.Player1InputDevice == null)
                {
                    gameConfig.PlayerConfigs[0].CharacterController = TrainingController;
                }
                else if (EHGameInstance.Instance.Player2InputDevice == null)
                {
                    gameConfig.PlayerConfigs[1].CharacterController = TrainingController;
                }
            }
           
            for (int i = 0; i < gameConfig.PlayerConfigs.Length; ++i)
            {
                if (gameConfig.PlayerConfigs[i].CharacterController is EHPlayerController)
                {
                    gameConfig.PlayerConfigs[i].CharacterController = TrainingPlayerController;
                }
            }
            base.LoadFromMatchConfig(gameConfig, WorldSettings);
        }

        protected override FSpawnPointData GetSpawnPointData()
        {
            return GameWorldSettings.GetSpawnPointDataByRegion(TrainingSpawnRegion, IsSpawnFlipped);
        }

        public override void UpdateGameFrame()
        {
            if (TrainingFramesPassed % FrameTimeScale == 0)
            {
                base.UpdateGameFrame();
            }
        }

        // In slow motion, UpdateGameFrame skips frames based on TrainingFramesPassed, which is not part of the saved
        // state, so a replay would skip different frames than the original. Only test at normal speed.
        protected override bool CanRunRollbackTestThisFrame() => FrameTimeScale == 1;

        public EHTrainingHitbox GetTrainingHitboxSprite() => TrainingHitbox;
        public EHTrainingCollider2D GetTrainingColliderSprite() => TrainingCollider;
        public EHTrainingHitstunMeter GetTrainingHitstunMeter() => TrainingHitstunMeter;

        private void SetTrainingGameModeTimeScale(ETrainingTimeScale TimeScale)
        {
            if (this.TimeScale == TimeScale) return;
            
            this.TimeScale = TimeScale;
            switch (TimeScale)
            {
                case ETrainingTimeScale.Scale_1: FrameTimeScale = 1;
                    return;
                case ETrainingTimeScale.Scale_2: FrameTimeScale = 2;
                    return;
                case ETrainingTimeScale.Scale_4: FrameTimeScale = 4;
                    return;
            }
        }

        public void OnTrainingGameUserSettingsChanged()
        {
            EHGameUserSettings Settings = EHGameInstance.Instance.GetGameUserSettings();
            SetTrainingGameModeTimeScale(Settings.GetTrainingTimeScale());
        }
    }
}

