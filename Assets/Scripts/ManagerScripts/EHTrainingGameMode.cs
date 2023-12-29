using UnityEngine;


namespace EmptyHouseGames.Training
{
    public class EHTrainingGameMode : EHLocalGameMode
    {
        [SerializeField] private EHTrainingController TrainingController;
        [SerializeField] private EHPlayerControllerTraining TrainingPlayerController;
        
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

            for (int i = 0; i < gameConfig.PlayerConfigs.Length; ++i)
            {
                if (gameConfig.PlayerConfigs[i].CharacterController is EHPlayerController)
                {
                    gameConfig.PlayerConfigs[i].CharacterController = TrainingPlayerController;
                }
            }
            base.LoadFromMatchConfig(gameConfig, WorldSettings);
        }
    }
}

