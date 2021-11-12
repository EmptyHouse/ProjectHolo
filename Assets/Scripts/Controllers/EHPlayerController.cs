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
    public EButtonInput[] ButtonInputs;
    public EHControllerMapping PlayerControllerMapping;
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
        if (ButtonInputs.Length != (int)EPlayerInput.Size)
        {
            ButtonInputs = new EButtonInput[(int)EPlayerInput.Size];
        }
    }
    #endregion monobehaviour methods

    #region override methods
    protected override void UpdateControllerState()
    {
        ResetCurrentInputState();
        foreach (PlayerControllerInput playerInput in PlayerControllerMapping.PlayerButtonInputList)
        {
            if (playerInput.IsButtonHeld())
            {
                SetButtonHeld(ButtonInputs[(int)playerInput.PlayerInput], true);
            }
        }
        SetHorizontalAxis(GetAxisFromPlayerInput(CachedHorizontalInput));
        SetVerticalAxis(GetAxisFromPlayerInput(CachedVerticalInput));
        base.UpdateControllerState();
    }
    #endregion override methods

    public void SetPlayerNumber(byte PlayerNum)
    {
        CachedHorizontalInput = HorizontalInput;
        CachedVerticalInput = VerticalInput;
        if (!PlayerControllerMapping.IsKeyboard)
        {
            this.PlayerNum = PlayerNum;
             CachedHorizontalInput += "_" + PlayerNum.ToString();
             CachedVerticalInput += "_" + PlayerNum.ToString();
            PlayerControllerInput[] PlayerInputList = PlayerControllerMapping.PlayerButtonInputList;
            for (int i = 0; i < PlayerInputList.Length; ++i)
            {
                PlayerInputList[i].ButtonKey = (KeyCode)((int)PlayerInputList[i].ButtonKey + ((int)(KeyCode.Joystick1Button0 - KeyCode.JoystickButton0) * PlayerNum));
            }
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
    public KeyCode ButtonKey;
    public bool IsButtonHeld()
    {
        return Input.GetKey(ButtonKey);
    }
}
