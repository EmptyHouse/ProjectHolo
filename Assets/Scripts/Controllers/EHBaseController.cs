using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHBaseController : MonoBehaviour, ITickable, ISerializable
{
    public class ControllerState : EHStateHolder
    {
        public ushort CurrentControllerState;
        public ushort PreviousControllerState;

        public bool GetButtonHeld(EButtonInput ButtonInput)
        {
            return (CurrentControllerState & (ushort)ButtonInput) != 0;
        }

        public bool GetButtonUp(EButtonInput ButtonInput)
        {
            return ((PreviousControllerState & (ushort)ButtonInput) == 0) && ((CurrentControllerState & (ushort)ButtonInput) != 0);
        }

        public bool GetButtonDown(EButtonInput ButtonInput)
        {
            return ((CurrentControllerState & (ushort)ButtonInput) == 0) && ((PreviousControllerState & (ushort)ButtonInput) != 0);
        }
    }

    public enum EButtonInput : ushort
    {
        Up = 0x0001,
        Down = 0x0002,
        Left = 0x0004,
        Right = 0x0008,
        Light = 0x0010,
        Medium = 0x0020,
        Heavy = 0x0040,
        Special = 0x0080,
        Grab = 0x0100,
        Dash = 0x0200,
    }

    #region members
    protected ControllerState controllerState;
    #endregion members

    #region override methods
    public void Tick()
    {
        UpdateControllerState();
    }

    public virtual EHStateHolder SaveStateHolder()
    {
        return controllerState;
    }

    public virtual void LoadStateHolder(EHStateHolder ReloadState)
    {
        controllerState = (ControllerState)ReloadState;
    }
    #endregion override methods

    protected virtual void UpdateControllerState()
    {
        controllerState.PreviousControllerState = controllerState.CurrentControllerState;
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

    public void SetButtonHeld(EButtonInput ButtonInput, bool IsButtonHeld)
    {
        if (IsButtonHeld)
        {
            controllerState.CurrentControllerState |= (ushort)ButtonInput;
        }
        else
        {
            controllerState.CurrentControllerState &= (ushort)(~ButtonInput);
        }
    }
    #endregion getter methods



}
