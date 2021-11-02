using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHPlayerController : EHBaseController, ITickable
{
    public const float JoystickThreshold = .45f;
    public const string HorizontalInput = "Horizontal";
    public const string VerticalInput = "Vertical";
    private string CachedHorizontalInput;
    private string CachedVerticalInput;
    public enum EPlayerInput
    {
        Light,
        Medium,
        Heavy,
        Special,
        Grab,
        Dash,
        Burst,
        Size,
    }

    // NOTE: This will need to be moved to a scriptable object later. Assign a scriptable object to indicate what buttons the player will be using
    public PlayerControllerInput[] PlayerButtonInpuList;
    protected byte PlayerNum = 1;

    #region monobehaivour methods
    private void Awake()
    {
        if (CharacterToSpawn != null)
        {
            CharacterToSpawn.PossessCharacter(this);
        }
    }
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
        ResetCurrentInputState();
        foreach (PlayerControllerInput playerInput in PlayerButtonInpuList)
        {
            if (playerInput.IsButtonHeld())
            {
                SetButtonHeld(playerInput.InGameButtonInput, true);
            }
        }
        SetHorizontalAxis(GetAxisFromPlayerInput(CachedHorizontalInput));
        SetVerticalAxis(GetAxisFromPlayerInput(CachedVerticalInput));
        base.UpdateControllerState();
    }
    #endregion override methods

    public void SetPlayerNumber(byte PlayerNum)
    {
        this.PlayerNum = PlayerNum;
        CachedHorizontalInput = HorizontalInput + "_" + PlayerNum.ToString();
        CachedVerticalInput = VerticalInput + "_" + PlayerNum.ToString();
        for (int i = 0; i < PlayerButtonInpuList.Length; ++i)
        {
            PlayerButtonInpuList[i].ButtonKey = (KeyCode)((int)PlayerButtonInpuList[i].ButtonKey + ((int)(KeyCode.Joystick1Button0 - KeyCode.JoystickButton0) * PlayerNum));
        }
    }

    private int GetAxisFromPlayerInput(string AxisId)
    {
        float AxisValue = Input.GetAxisRaw(AxisId);
        if (Mathf.Abs(AxisValue) < JoystickThreshold) return 0;
        return (int)Mathf.Sign(AxisValue);
    }
}

[System.Serializable]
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
