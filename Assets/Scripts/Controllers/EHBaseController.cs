using System.Collections;
using System.Collections.Generic;
using UnityEngine.Events;
using UnityEngine;

public class EHBaseController : MonoBehaviour, ITickable
{
    

    [System.Flags]
    public enum EButtonInput : byte
    {
        None = 0x00,
        Up = 0x01,
        Down = 0x02,
        Left = 0x04,
        Right = 0x08,
        Light = 0x10,
        Medium = 0x20,
        Heavy = 0x40,
        Special = 0x80,
    }

    #region members
    // The number of frames between an input occuring and the event taking place. This will be used as local lag in game, but to help with networking as well
    public const int InputButtonDelay = 3;

    public EHPlayableCharacter CharacterToSpawn { get; set; }

    protected EButtonInput[] InputHistory = new EButtonInput[10000];
    protected ushort CurrentFrame { get { return EHGameInstance.Instance.GameState.CurrentFrame; } }
    public EButtonInput CurrentInput { get { return InputHistory[CurrentFrame]; } }
    public EButtonInput PreviousInput { get { return CurrentFrame - 1 >= 0 ? InputHistory[CurrentFrame - 1] : EButtonInput.None; } }
    #endregion members

    #region events
    // Event triggered whenever a button down event occurs
    public UnityAction<EButtonInput> OnButtonPressedEvent;
    // Event triggered whenever a button released event occurs
    public UnityAction<EButtonInput> OnButtonReleasedEvent;
    private int LastAppliedFrame;
    #endregion events

    #region override methods
    protected virtual void Awake()
    {

    }

    public virtual void Tick()
    {
        UpdateControllerState();
    }

    MonoBehaviour ITickable.BaseBehaviour { get { return this; } }
    #endregion override methods
    /// <summary>
    /// Call this method when we want to update the input array with the current input at this frame.
    /// NOTE: do not call this method when perfroming rollback
    /// </summary>
    public void TickInput()
    {
        InputHistory[(CurrentFrame + InputButtonDelay) % InputHistory.Length] = GetCurrentInputState();
    }

    protected virtual void UpdateControllerState()
    {
        // Process our button events
        EButtonInput ButtonEvents = CurrentInput ^ PreviousInput;
        if (ButtonEvents != 0)
        {
            if ((ButtonEvents & CurrentInput) != 0)
            {
                OnButtonPressedEvent?.Invoke(ButtonEvents & CurrentInput);
            }
            if ((ButtonEvents & ~CurrentInput) != 0)
            {
                OnButtonReleasedEvent?.Invoke(ButtonEvents & ~CurrentInput);
            }
        }
    }

    protected virtual EButtonInput GetCurrentInputState()
    {
        // By default, the base controller will add the 
        int CurrentFrame = EHGameInstance.Instance.GameState.CurrentFrame;
        if (LastAppliedFrame >= CurrentFrame)
        {
            return GetInputAtGameFrame(CurrentFrame);// In the case of networked controller we may assign inputs before reaching them in the game
        }
        return GetInputAtGameFrame(CurrentFrame - 1);// else we will assign the previous input as the game frame
    }

    // Returns the input at frame
    public EButtonInput GetInputAtGameFrame(int GameFrame)
    {
        if (GameFrame < 0 || GameFrame >= InputHistory.Length)
        {
            return EButtonInput.None;
        }
        return InputHistory[GameFrame];
    }

    public void AssignButtonInputAtFrame(int GameFrame, EButtonInput ButtonInput)
    {
        InputHistory[GameFrame] = ButtonInput;
        LastAppliedFrame = LastAppliedFrame > GameFrame ? LastAppliedFrame : GameFrame;
    }

    /// <summary>
    /// Returning true means that the buttoninput changed this frame. Returns the current Button Input State.
    /// </summary>
    /// <param name="ButtonInput"></param>
    /// <returns></returns>
    public bool GetUpdatedButtonInput(out EButtonInput ButtonInput)
    {
        ButtonInput = CurrentInput;
        if (WasButtonEvent())
        {
            return true;
        }
        return false;
    }

    #region getter methods
    // Returns true if the button was pressed this frame. False all other frames even if currently held
    public bool GetButtonDown(EButtonInput ButtonInput)
    {
        return (CurrentInput & ButtonInput) == ButtonInput && ((PreviousInput ^ CurrentInput) & ButtonInput) == ButtonInput;
    }

    // Returns true if the button is currently being held
    public bool GetButtonHeld(EButtonInput ButtonInput)
    {
        return (CurrentInput & ButtonInput) != 0;
    }

    // Returns true if the button was released this frame
    public bool GetButtonUp(EButtonInput ButtonInput)
    {
        return (PreviousInput & ButtonInput) == ButtonInput && ((PreviousInput ^ CurrentInput) & ButtonInput) == ButtonInput;
    }

    public bool WasButtonEvent()
    {
        return (CurrentInput ^ PreviousInput) != EButtonInput.None;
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
    #endregion getter methods
    // This should only be accessed by the network GameMode/Manager. Otherwise the inputs will be updated every frame as normal
    public void RewriteInputHistory(ushort EndFrame, byte[] Inputs)
    {
        for (int i = 0; i < Inputs.Length; ++i)
        {
            InputHistory[EndFrame - i] = (EButtonInput)Inputs[i];
        }
    }
}
[System.Serializable]
public struct FButtonNetworkData
{
    public ushort Input;
    public ushort Frame;
}
