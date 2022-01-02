using System.Collections;
using System.Collections.Generic;
using UnityEngine;


namespace EmptyHouseGames.ProjectHolo.Network
{
    public class EHRollbackManager
    {
        public ushort LastUpdatedFrame;

        public bool RequiresRollback(byte PlayerId, int EndFrame, byte[] Inputs, out int RollbackFrame)
        {
            int FrameToCompare;
            EHBaseController Controller = EHGameInstance.Instance.GameState.GetPlayerControllerByIndex(PlayerId);
            for (int i = 0; i < Inputs.Length; ++i)
            {
                FrameToCompare = EndFrame - Inputs.Length + 1 + i;
                if (Controller.GetInputAtGameFrame(FrameToCompare) != (EHBaseController.EButtonInput)Inputs[i])
                {

                    RollbackFrame = FrameToCompare;
                    return true;
                }
            }
            RollbackFrame = 0;
            return false;
        }

        public void RollbackInputs(byte PlayerId, int EndFrame, int RollbackFrame, byte[] Inputs)
        {
            EHBaseController Controller = EHGameInstance.Instance.GameState.GetPlayerControllerByIndex(PlayerId);
            int StartFrame = EndFrame - Inputs.Length + 1;
            int InputOffset = RollbackFrame - StartFrame;
            Debug.Log("Assigning To: " + EndFrame);
            for (int i = InputOffset; i < Inputs.Length; ++i)
            {
                Controller.AssignButtonInputAtFrame(StartFrame + i, (EHBaseController.EButtonInput)Inputs[i]);
            }
            EHNetworkedGameMode GameMode = (EHNetworkedGameMode)EHGameInstance.Instance.GameMode;
            int CurrentGameFrame = EHGameInstance.Instance.GameState.CurrentFrame;
            for (int i = EndFrame + 1; i <= CurrentGameFrame; ++i)
            {
                Controller.AssignButtonInputAtFrame(i, Controller.GetInputAtGameFrame(i - 1));// Assign all inputs up to the game's current frame to be the last known input
            }

            GameMode.ReloadStateAtFrame(RollbackFrame);
            while (EHGameInstance.Instance.GameState.CurrentFrame < CurrentGameFrame)
            {
                GameMode.UpdateGameFrame();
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

