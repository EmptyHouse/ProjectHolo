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
        [SerializeField] private EHTrainingHitbox TrainingHitbox;
        [SerializeField] private EHTrainingCollider2D TrainingCollider;
        [SerializeField] private EHTrainingHitstunMeter TrainingHitstunMeter;

        private ESpawnRegion TrainingSpawnRegion;
        private bool IsSpawnFlipped;

        protected override bool UsesEndMatchMenu() => false;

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
                // Destroy is deferred, so on a scene load the next scene's game mode may already have set its own speed
                if (EHGameInstance.Instance.GameMode == this)
                {
                    // EHGameInstance also resets this on the next scene load; this covers the time until then
                    Time.fixedDeltaTime = EHTime.FixedDeltaTime;
                }
                EHGameUserSettings Settings = EHGameInstance.Instance.GetGameUserSettings();
                if (Settings)
                {
                    Settings.OnTrainingOptionsChanged -= OnTrainingGameUserSettingsChanged;
                }
            }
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

        public EHTrainingHitbox GetTrainingHitboxSprite() => TrainingHitbox;
        public EHTrainingCollider2D GetTrainingColliderSprite() => TrainingCollider;
        public EHTrainingHitstunMeter GetTrainingHitstunMeter() => TrainingHitstunMeter;

        /// <summary>
        /// Slow motion spaces the fixed steps further apart in real time. The game ticks once per fixed step, so it
        /// runs fewer ticks per second, but every tick is a whole normal tick (input read + full game frame): nothing
        /// in the simulation changes and no input is dropped. Simulation code uses EHTime.DeltaTime (always 1/60),
        /// never Time.fixedDeltaTime, so this does not change how far anything moves per tick.
        /// </summary>
        private void SetTrainingGameModeTimeScale(ETrainingTimeScale TimeScale)
        {
            // Always applied, even when unchanged: EHGameInstance resets fixedDeltaTime on scene load before this runs
            int FramesPerTick = TimeScale switch
            {
                ETrainingTimeScale.Scale_2 => 2,
                ETrainingTimeScale.Scale_4 => 4,
                _ => 1,
            };
            Time.fixedDeltaTime = EHTime.FixedDeltaTime * FramesPerTick;
        }

        public void OnTrainingGameUserSettingsChanged()
        {
            EHGameUserSettings Settings = EHGameInstance.Instance.GetGameUserSettings();
            SetTrainingGameModeTimeScale(Settings.GetTrainingTimeScale());
        }
    }
}

