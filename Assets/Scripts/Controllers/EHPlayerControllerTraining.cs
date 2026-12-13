using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.World;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.InputSystem.InputAction;

namespace EmptyHouseGames.ProjectHolo.Controllers
{
    public class EHPlayerControllerTraining : EHPlayerController
    {
        private const string TrainingResetName = "TrainingReset";
        private const string TrainingRecordStartEnd = "TrainingRecord";
        private const string TrainingPlayback = "TrainingPlayback";

        protected override void Start()
        {
            base.Start();
            if (EHGameInstance.Instance.GameState is EHTrainingGameState TrainingGameState)
            {
                OpponentTrainingController = TrainingGameState.GetTrainingController();
                if (OpponentTrainingController)
                {
                    OpponentTrainingController.OnRecordingStateUpdated += OnRecordingStateUpdated;
                }
            }
        }

        


        protected override void InitializePlayerInputs()
        {
            base.InitializePlayerInputs();
            InputAction TrainingResetAction = InGamePlayerInput.FindAction(TrainingResetName);
            InputAction TrainingRecordAction = InGamePlayerInput.FindAction(TrainingRecordStartEnd);
            InputAction TrainingPlaybackAction = InGamePlayerInput.FindAction(TrainingPlayback);
            
            TrainingResetAction.started += OnTrainingResetPressed;
            TrainingRecordAction.started += OnTrainingRecordPressed;
            TrainingPlaybackAction.started += OnTrainingPlaybackPressed;
        }

        protected override void UninitializePlayerInputs()
        {
            base.UninitializePlayerInputs();
            InputAction TrainingResetAction = InGamePlayerInput.FindAction(TrainingResetName);
            InputAction TrainingRecordAction = InGamePlayerInput.FindAction(TrainingRecordStartEnd);
            InputAction TrainingPlaybackAction = InGamePlayerInput.FindAction(TrainingPlayback);
            
            TrainingResetAction.started -= OnTrainingResetPressed;
            TrainingRecordAction.started -= OnTrainingRecordPressed;
            TrainingPlaybackAction.started -= OnTrainingPlaybackPressed;
        }

        private void OnTrainingResetPressed(CallbackContext context)
        {
            if ((OpponentTrainingController && OpponentTrainingController.RecordingState != ERecordingState.None) || 
                EHGameInstance.Instance.GameState.r_MatchState != EHGameState.EMatchState.InMatch) return;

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
        
        #region training recording
        private EHTrainingController OpponentTrainingController;
        public override void TickInput()
        {
            if (IsRecording)
            {
                OpponentTrainingController.UpdateRecordedInput(CachedButtonInput);
                AssignTrueButtonInputAtFrame(CurrentFrame, EButtonInput.None);
                return;
            }
            base.TickInput();
        }

        private bool IsRecording;
        private void OnTrainingRecordPressed(CallbackContext Context)
        {
            if (OpponentTrainingController)
            {
                if (OpponentTrainingController.RecordingState == ERecordingState.None)
                    OpponentTrainingController.BeginRecording();
                else if (OpponentTrainingController.RecordingState == ERecordingState.Recording)
                    OpponentTrainingController.EndRecording();
            }
        }

        private void OnTrainingPlaybackPressed(CallbackContext Context)
        {
            if (EHGameInstance.Instance.GameState.r_MatchState != EHGameState.EMatchState.InMatch) return;
            if (OpponentTrainingController)
            {
                if (OpponentTrainingController.RecordingState == ERecordingState.None) 
                    OpponentTrainingController.BeginPlayback();
                else if (OpponentTrainingController.RecordingState == ERecordingState.Playback)
                    OpponentTrainingController.EndPlayback();
            }
        }
        
        private void OnRecordingStateUpdated(ERecordingState NewRecordingState)
        {
            if (IsRecording && NewRecordingState == ERecordingState.None) OnTrainingRecordEnded();
            if (!IsRecording && NewRecordingState == ERecordingState.Recording) OnTrainingRecordStarted();
        }

        private void OnTrainingRecordStarted()
        {
            if (EHGameInstance.Instance.GameState.r_MatchState != EHGameState.EMatchState.InMatch) return;
            AssignTrueButtonInputAtFrame(CurrentFrame, EButtonInput.None);
            IsRecording = true;
        }

        private void OnTrainingRecordEnded()
        {
            IsRecording = false;
        }
        #endregion
    }
}

