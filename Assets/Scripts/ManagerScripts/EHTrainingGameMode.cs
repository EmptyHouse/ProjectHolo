using UnityEngine;


namespace EmptyHouseGames.Training
{
    public class EHTrainingGameMode : EHLocalGameMode
    {
        [SerializeField] private EHTrainingController TrainingController;
        protected override void LoadFromMatchConfig(EHMatchConfig gameConfig, FWorldSettings WorldSettings)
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
            
            base.LoadFromMatchConfig(gameConfig, WorldSettings);
        }
    }
}

