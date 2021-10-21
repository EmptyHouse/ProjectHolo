using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHPlayerController : EHBaseController, ITickable
{
    public enum EDirectionalInput
    {
        Up, Down, Left, Right,
    }

    public enum EPlayerInput
    {
        Light,
        Medium,
        Heavy,
        Special,
        Dash,
        Burst,
        Size,
    }

    // NOTE: This will need to be moved to a scriptable object later. Assign a scriptable object to indicate what buttons the player will be using
    private PlayerControllerInput[] PlayerButtonInpuList;

    #region monobehaivour methods
    private void OnValidate()
    {
        for (int i = 0; i < PlayerButtonInpuList.Length; ++i)
        {
            PlayerButtonInpuList[i].PlayerInput = (EPlayerInput)i;
        }
    }
    #endregion monobehaviour methods

    #region override methods
    protected override void UpdateControllerState()
    {
        foreach (PlayerControllerInput playerInput in PlayerButtonInpuList)
        {
            SetButtonHeld(playerInput.InGameButtonInput, playerInput.IsButtonHeld());
        }
        base.UpdateControllerState();
    }
    #endregion override methods
}

public struct PlayerControllerInput
{
    public EHPlayerController.EPlayerInput PlayerInput;
    public EHBaseController.EButtonInput InGameButtonInput;
    public KeyCode ButtonKey;
    public bool IsButtonHeld()
    {
        return Input.GetKey(ButtonKey);
    }
}
