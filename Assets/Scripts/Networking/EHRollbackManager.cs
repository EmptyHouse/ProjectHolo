using System.Collections;
using System.Collections.Generic;
using UnityEngine;


namespace EmptyHouseGames.ProjectHolo.Network
{
    public class EHRollbackManager
    {
        public static int LastUpdatedFrame;

        public bool RequiresRollback(byte PlayerId, int EndFrame, byte[] Inputs, out int RollbackFrame)
        {
            LastUpdatedFrame = EndFrame;
            int FrameToCompare;
            int StartFrame = EndFrame - Inputs.Length + 1;
            EHBaseController Controller = EHGameInstance.Instance.GameState.GetPlayerControllerByIndex(PlayerId);
            for (int i = 0; i < Inputs.Length; ++i)
            {
                FrameToCompare = StartFrame + i;
                if ((byte)Controller.GetInputAtGameFrame(FrameToCompare) != Inputs[i])
                {
                    RollbackFrame = FrameToCompare;
                    Debug.Log("MisMatch: " + FrameToCompare + " INDEX: " + i + "  " + Controller.GetInputAtGameFrame(FrameToCompare));
                    EHDebug.DebugPrintByteArray(Inputs);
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
            for (int i = 0; i < Inputs.Length; ++i)
            {
                EHBaseController.EButtonInput ButtonInput = Controller.GetInputAtGameFrame(StartFrame + i);
                if ((byte)ButtonInput != Inputs[i])
                {
                    Debug.Log("Assigning New Input: " + ButtonInput + "  " + (EHBaseController.EButtonInput)Inputs[i] + "  " + (StartFrame + 1));
                }
                Controller.AssignButtonInputAtFrame(StartFrame + i, (EHBaseController.EButtonInput)Inputs[i]);
            }
            EHNetworkedGameMode GameMode = (EHNetworkedGameMode)EHGameInstance.Instance.GameMode;
            int CurrentGameFrame = EHGameInstance.Instance.GameState.CurrentFrame;
            for (int i = EndFrame + 1; i <= CurrentGameFrame+1; ++i)
            {
                Controller.AssignButtonInputAtFrame(i, Controller.GetInputAtGameFrame(i - 1));// Assign all inputs up to the game's current frame to be the last known input
            }
            if (RollbackFrame < CurrentGameFrame)
            {
                GameMode.ReloadStateAtFrame(RollbackFrame);
                Debug.Log("RollingBack: " + CurrentGameFrame + "  " + RollbackFrame);
                while (EHGameInstance.Instance.GameState.CurrentFrame < CurrentGameFrame)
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

