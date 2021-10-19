using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHPlayerController : EHBaseController, ITickable
{
    public enum EPlayerInput
    {
        Light,
        Medium,
        Heavy,
        Special,
        Dash,
        Size,
    }


    private PlayerControllerInput[] PlayerButtonInpuList;

    #region monobehaivour methods
    private void OnValidate()
    {
        for (int i = 0; i < PlayerButtonInpuList.Length; ++i)
        {
            PlayerButtonInpuList[i].ButtonInput = (EPlayerInput)i;
        }
    }
    #endregion monobehaviour methods
}

public struct PlayerControllerInput
{
    public EHPlayerController.EPlayerInput ButtonInput;
    public KeyCode ButtonKey;
}
