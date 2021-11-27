using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.InputSystem.InputAction;

// This is our human input controller script. Nothing in this script will need to be rolledback
// All player controllers should be local, therefore should not changed based on the state of the game
public class EHPlayerController : EHBaseController
{
    // The delay between pressing an input and the action being performed
    // Important for rollback to so that we have a buffer between inputs
    private const int BUTTON_INPUT_DELAY = 3;

    public const float JoystickThreshold = .45f;
    private PlayerInput InGamePlayerInput;

    // NOTE: This will need to be moved to a scriptable object later. Assign a scriptable object to indicate what buttons the player will be using
    protected byte PlayerNum = 1;
    // Since this is on an event system we will cache the values and update on every tick to the base controller
    private InputAction MoveAction;
    private EButtonInput CachedButtonInput;
    private EHDelayContainer DelayedInputBuffer = new EHDelayContainer();

    #region monobehaivour methods
    private void Awake()
    {
        if (CharacterToSpawn != null)
        {
            CharacterToSpawn.PossessCharacter(this);
        }
        InGamePlayerInput = GetComponent<PlayerInput>();
        InitializePlayerInputs();
    }
    #endregion monobehaviour methods

    #region override methods
    protected override void UpdateControllerState()
    {
        SetCurrentInputState(DelayedInputBuffer.GetDelayedInput());
        Vector2 PlayerAxis = MoveAction.ReadValue<Vector2>();
        SetHorizontalAxis(GetAxisFromPlayerInput(PlayerAxis.x));
        SetVerticalAxis(GetAxisFromPlayerInput(PlayerAxis.y));
        EHDebugUI.Instance.PrintMessage(PlayerAxis.ToString());
        base.UpdateControllerState();
        DelayedInputBuffer.SetNextFrameInput(CachedButtonInput);
    }
    #endregion override methods
    private int GetAxisFromPlayerInput(float rawAxisValue)
    {
        if (Mathf.Abs(rawAxisValue) < JoystickThreshold) return 0;
        return (int)Mathf.Sign(rawAxisValue);
    }

    private void UpdateCachedInput(EButtonInput ButtonInput, bool IsPressed)
    {
        if (IsPressed)
        {
            CachedButtonInput |= ButtonInput;
        }
        else
        {
            CachedButtonInput &= (~ButtonInput);
        }
    }

    #region input action events
    private void InitializePlayerInputs()
    {
        InputAction LightAction = InGamePlayerInput.actions["Light"];
        LightAction.started += OnLightAction;
        LightAction.canceled += OnLightAction;
        InputAction MediumAction = InGamePlayerInput.actions["Medium"];
        MediumAction.started += OnMediumAction;
        MediumAction.canceled += OnMediumAction;
        InputAction HeavyAction = InGamePlayerInput.actions["Heavy"];
        HeavyAction.started += OnHeavyAction;
        HeavyAction.canceled += OnHeavyAction;
        InputAction SpecialAction = InGamePlayerInput.actions["Special"];
        SpecialAction.started += OnSpecialAction;
        SpecialAction.canceled += OnSpecialAction;
        MoveAction = InGamePlayerInput.actions["Move"];
    }

    // Should be fine to have these be event based. Assumedly this should be called immediately when the button is pressed, so caching them shouldn't effect the order. 
    // Just don't use these as events outside of this script
    private void OnLightAction(CallbackContext Context) { UpdateCachedInput(EButtonInput.Light, Context.ReadValueAsButton()); }
    private void OnMediumAction(CallbackContext Context) { UpdateCachedInput(EButtonInput.Medium, Context.ReadValueAsButton()); }
    private void OnHeavyAction(CallbackContext Context) { UpdateCachedInput(EButtonInput.Heavy, Context.ReadValueAsButton()); }
    private void OnSpecialAction(CallbackContext Context) { UpdateCachedInput(EButtonInput.Special, Context.ReadValueAsButton()); }
    #endregion input action events

    // Contains a reference to our player's last set inputs. In the future we may want to offer players various delayed input settings.
    // For now we will hard lock it to a 3 frame delay
    private class EHDelayContainer
    {
        private EButtonInput[] ButtonInputs = new EButtonInput[EHPlayerController.BUTTON_INPUT_DELAY + 1];
        private byte CurrentIndex = 0;
        // Returns the input that was set in the defined frame 
        public EButtonInput GetDelayedInput()
        {
            return ButtonInputs[(CurrentIndex + EHPlayerController.BUTTON_INPUT_DELAY) % ButtonInputs.Length];
        }

        // Adds another input to our buffer. This should happen at the end of our calculation
        public void SetNextFrameInput(EButtonInput ButtonInput)
        {
            ButtonInputs[CurrentIndex++] = ButtonInput;
            CurrentIndex %= (byte)ButtonInputs.Length;
        }
    }
}