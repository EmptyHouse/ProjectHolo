using UnityEngine;


namespace EmptyHouseGames.Training
{
    public class EHTrainingGameMode : EHLocalGameMode
    {
        [SerializeField] private EHTrainingController TrainingController;
        protected override void LoadFromMatchConfig(EHMatchConfig gameConfig, FWorldSettings WorldSettings)
        {
            gameConfig.PlayerConfigs[1].CharacterController = TrainingController;
            base.LoadFromMatchConfig(gameConfig, WorldSettings);
        }
    }
}

