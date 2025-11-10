using System.Collections;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo.Controllers;
using EmptyHouseGames.ProjectHolo.Managers;


namespace EmptyHouseGames.ProjectHolo.Network
{
    public class EHRollbackManager
    {
        public static int LastUpdatedFrame;

        public EHRollbackManager()
        {
            LastUpdatedFrame = 0;
        }
        
        /// <summary>
        /// Check if we need to rollback due to mis matching inputs
        /// </summary>
        /// <param name="PlayerId"></param>
        /// <param name="EndFrame"></param>
        /// <param name="Inputs"></param>
        /// <param name="RollbackFrame"></param>
        /// <returns></returns>
        public bool RequiresRollback(byte PlayerId, int EndFrame, byte[] Inputs, out int RollbackFrame)
        {
            LastUpdatedFrame = EndFrame;
            int FrameToCompare;
            int StartFrame = EndFrame - Inputs.Length + 1;
            EHBaseController Controller = EHGameInstance.Instance.GameState.GetPlayerControllerByIndex(PlayerId);
            for (int i = 0; i < Inputs.Length; ++i)
            {
                FrameToCompare = StartFrame + i;
                if ((byte)Controller.GetTrueButtonInputAtFrame(FrameToCompare) != Inputs[i])
                {
                    RollbackFrame = FrameToCompare;
                    return true;
                }
            }
            RollbackFrame = 0;
            return false;
        }

        /// <summary>
        /// Updates the inputs of our opponents controller and rollsback if necessary.
        /// </summary>
        /// <param name="PlayerId"></param>
        /// <param name="EndFrame"></param>
        /// <param name="RollbackFrame"></param>
        /// <param name="Inputs"></param>
        public void RollbackInputs(byte PlayerId, int EndFrame, int RollbackFrame, byte[] Inputs)
        {
            EHBaseController Controller = EHGameInstance.Instance.GameState.GetPlayerControllerByIndex(PlayerId);
            int StartFrame = EndFrame - Inputs.Length + 1;
            for (int i = 0; i < Inputs.Length; ++i)
            {
                EHBaseController.EButtonInput ButtonInput = Controller.GetTrueButtonInputAtFrame(StartFrame + i);
                Controller.AssignTrueButtonInputAtFrame(StartFrame + i, (EHBaseController.EButtonInput)Inputs[i]);
            }
            EHNetworkedGameMode GameMode = (EHNetworkedGameMode)EHGameInstance.Instance.GameMode;
            int CurrentGameFrame = EHGameInstance.Instance.GameState.r_CurrentFrame;
            for (int i = EndFrame + 1; i <= CurrentGameFrame+1; ++i)
            {
                Controller.AssignTrueButtonInputAtFrame(i, Controller.GetTrueButtonInputAtFrame(i - 1));// Assign all inputs up to the game's current frame to be the last known input
            }
            
            // if our rollback frame plus input buffer is greater than the current frame we do not need to rollback
            if (RollbackFrame + EHBaseController.InputButtonDelay < CurrentGameFrame)
            {
                GameMode.ReloadStateAtFrame(RollbackFrame);
                while (EHGameInstance.Instance.GameState.r_CurrentFrame < CurrentGameFrame)
                {
                    GameMode.UpdateGameFrame();
                }
            }
            GameMode.ClearStatesAtFrame(EndFrame);
        }

        public void ClearSerializedStatesAtFrame(int Frame)
        {
            EHNetworkedGameMode GameMode = (EHNetworkedGameMode)(EHGameInstance.Instance.GameMode);
            GameMode.ClearStatesAtFrame(Frame);
        }
    }
}

