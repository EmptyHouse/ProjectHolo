using System.Collections;
using System.Collections.Generic;
using UnityEngine.Events;
using UnityEngine;

public class EHBaseController : MonoBehaviour, ITickable, ISerializable
{
    public class EHControllerState : EHStateHolder
    {
        public EButtonInput CurrentControllerState;
        public EButtonInput PreviousControllerState;

        public bool GetButtonHeld(EButtonInput ButtonInput)
        {
            return (CurrentControllerState & ButtonInput) != 0;
        }

        public bool GetButtonUp(EButtonInput ButtonInput)
        {
            return (PreviousControllerState & ButtonInput) == ButtonInput && ((PreviousControllerState ^ CurrentControllerState) & ButtonInput) == ButtonInput;
        }

        public bool GetButtonDown(EButtonInput ButtonInput)
        {
            return (CurrentControllerState & ButtonInput) == ButtonInput && ((PreviousControllerState ^ CurrentControllerState) & ButtonInput) == ButtonInput;
        }

        public bool WasButtonEvent()
        {
            return (CurrentControllerState ^ PreviousControllerState) != EButtonInput.None;
        }
    }

    [System.Flags]
    public enum EButtonInput : ushort
    {
        None = 0x0000,
        Up = 0x0001,
        Down = 0x0002,
        Left = 0x0004,
        Right = 0x0008,
        Light = 0x0010,
        Medium = 0x0020,
        Heavy = 0x0040,
        Special = 0x0080,
    }

    #region members
    public EHPlayableCharacter CharacterToSpawn;
    protected EHControllerState controllerState = new EHControllerState();
    protected List<EButtonInput> InputHistory = new List<EButtonInput>();
    #endregion members
    #region events
    // Event triggered whenever a button down event occurs
    public UnityAction<EButtonInput> OnButtonPressedEvent;
    // Event triggered whenever a button released event occurs
    public UnityAction<EButtonInput> OnButtonReleasedEvent;
    #endregion events
    #region override methods
    protected virtual void Awake()
    {
    }

    public virtual void Tick()
    {
        UpdateControllerState();
        controllerState.PreviousControllerState = controllerState.CurrentControllerState;
    }

    MonoBehaviour ITickable.BaseBehaviour { get { return this; } }

    public virtual EHStateHolder SaveStateHolder()
    {
        return controllerState;
    }

    public virtual void LoadStateHolder(EHStateHolder ReloadState)
    {
        controllerState = (EHControllerState)ReloadState;
    }
    #endregion override methods


    protected virtual void UpdateControllerState()
    {
        // Process our button events
        EButtonInput ButtonEvents = controllerState.CurrentControllerState ^ controllerState.PreviousControllerState;
        if (ButtonEvents != 0)
        {
            if ((ButtonEvents & controllerState.CurrentControllerState) != 0)
            {
                OnButtonPressedEvent?.Invoke(ButtonEvents & controllerState.CurrentControllerState);
            }
            if ((ButtonEvents & ~controllerState.CurrentControllerState) != 0)
            {
                OnButtonReleasedEvent?.Invoke(ButtonEvents & ~controllerState.CurrentControllerState);
            }
        }
    }

    protected void ResetCurrentInputState()
    {
        controllerState.CurrentControllerState = EButtonInput.None;
    }
    // make this protected again in the future
    public void SetCurrentInputState(EButtonInput ButtonInputState)
    {
        controllerState.CurrentControllerState = ButtonInputState;
    }

    /// <summary>
    /// Returning true means that the buttoninput changed this frame. Returns the current Button Input State.
    /// </summary>
    /// <param name="ButtonInput"></param>
    /// <returns></returns>
    public bool GetUpdatedButtonInput(ref EButtonInput ButtonInput)
    {
        ButtonInput = controllerState.CurrentControllerState;
        if (controllerState.WasButtonEvent())
        {
            return true;
        }
        return false;
    }

    #region getter methods
    // Returns true if the button was pressed this frame. False all other frames even if currently held
    public bool GetButtonDown(EButtonInput ButtonInput)
    {
        return controllerState.GetButtonDown(ButtonInput);
    }

    // Returns true if the button is currently being held
    public bool GetButtonHeld(EButtonInput ButtonInput)
    {
        return controllerState.GetButtonHeld(ButtonInput);
    }

    // Returns true if the button was released this frame
    public bool GetButtonUp(EButtonInput ButtonInput)
    {
        return controllerState.GetButtonUp(ButtonInput);
    }

    public int GetHorizontalAxis()
    {
        return (GetButtonHeld(EButtonInput.Left) ? -1 : 0) + (GetButtonHeld(EButtonInput.Right) ? 1 : 0);
    }

    public int GetVerticalAxis()
    {
        if (GetButtonHeld(EButtonInput.Up)) return 1;
        return GetButtonHeld(EButtonInput.Down) ? -1 : 0;
    }

    // Sets the current button state. This should happen right before UpdateControllerState().
    public void SetButtonHeld(EButtonInput ButtonInput, bool IsButtonHeld)
    {
        if (IsButtonHeld)
        {
            controllerState.CurrentControllerState |= ButtonInput;
        }
        else
        {
            controllerState.CurrentControllerState &= (~ButtonInput);
        }
    }

    public void SetHorizontalAxis(int AxisVal)
    {
        if (AxisVal == 0)
        {
            SetButtonHeld(EButtonInput.Right | EButtonInput.Left, false);
            return;
        }
        SetButtonHeld(EButtonInput.Right, AxisVal > 0);
        SetButtonHeld(EButtonInput.Left, AxisVal < 0);
    }

    public void SetVerticalAxis(int AxisVal)
    {
        if (AxisVal == 0)
        {
            SetButtonHeld(EButtonInput.Up | EButtonInput.Down, false);
            return;
        }
        SetButtonHeld(EButtonInput.Up, AxisVal > 0);
        SetButtonHeld(EButtonInput.Down, AxisVal < 0);
    }
    #endregion getter methods
}
[System.Serializable]
public struct FButtonNetworkData
{
    public ushort Input;
    public ushort Frame;
}
