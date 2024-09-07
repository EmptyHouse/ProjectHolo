using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.InputSystem.InputAction;

namespace EmptyHouseGames.Training
{
    public class EHPlayerControllerTraining : EHPlayerController
    {
        private const string TrainingResetName = "TrainingReset";

        protected override void InitializePlayerInputs()
        {
            base.InitializePlayerInputs();
            InputAction TrainingResetAction = InGamePlayerInput.FindAction(TrainingResetName);
            TrainingResetAction.started += OnTrainingButtonPressed;
        }

        protected override void UninitializePlayerInputs()
        {
            base.UninitializePlayerInputs();
            InputAction TrainingResetAction = InGamePlayerInput.FindAction(TrainingResetName);
            TrainingResetAction.started -= OnTrainingButtonPressed;
        }

        private void OnTrainingButtonPressed(CallbackContext context)
        {
            if (EHGameInstance.Instance.GameMode == null || !(EHGameInstance.Instance.GameMode is EHTrainingGameMode))
            {
                Debug.LogWarning("Invalid GameMode Used for this functionality");
                return;
            }
            EHTrainingGameMode TrainingGameMode = (EHTrainingGameMode)EHGameInstance.Instance.GameMode;
            int Vertical = GetVerticalAxis();
            int Horizontal = GetHorizontalAxis();
            if (Vertical > 0)
            {
                TrainingGameMode.FlipSpawnPositions();
            }

            if (Vertical < 0) TrainingGameMode.SetTrainingSpawnRegion(ESpawnRegion.Center);
            else if (Horizontal < 0) TrainingGameMode.SetTrainingSpawnRegion(ESpawnRegion.Left);
            else if (Horizontal > 0) TrainingGameMode.SetTrainingSpawnRegion(ESpawnRegion.Right);
            
            TrainingGameMode.ResetGameForRound(true);
        }
    }
}

