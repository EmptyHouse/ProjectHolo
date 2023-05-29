using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.InputSystem.InputAction;


/// <summary>
/// This is our human input controller script. Nothing in this script will need to be rolledback
/// All player controllers should be local, therefore should not change based on the state of the game 
/// </summary>
public class EHPlayerController : EHBaseController
{
    // The delay between pressing an input and the action being performed
    // Important for rollback to so that we have a buffer between inputs
    private const int BUTTON_INPUT_DELAY = 3;

    private const float JoystickThreshold = .45f;
    private PlayerInput InGamePlayerInput;

    // Since this is on an event system we will cache the values and update on every tick to the base controller
    private InputAction MoveAction;
    private EButtonInput CachedButtonInput;
    
    #region monobehaivour methods
    protected override void Awake()
    {
        base.Awake();
        InGamePlayerInput = GetComponent<PlayerInput>();
    }

    protected void Start()
    {
        InitializePlayerInputs();
    }
    #endregion monobehaviour methods

    #region override methods
    protected override EButtonInput GetCurrentInputState()
    {
        Vector2 PlayerAxis = MoveAction.ReadValue<Vector2>();
        UpdateHorizontalInput(PlayerAxis.x);
        UpdateVerticalInput(PlayerAxis.y);
        return CachedButtonInput;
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
        InputDevice PlayerDevice = PlayerNum == 1
            ? EHGameInstance.Instance.Player1InputDevice
            : EHGameInstance.Instance.Player2InputDevice;
        List<InputDevice> DeviceList = new List<InputDevice>();
        if (PlayerDevice != null) DeviceList.Add(PlayerDevice);
        
        if (!InGamePlayerInput.SwitchCurrentControlScheme(DeviceList.ToArray()))
        {
            Debug.LogWarning("Invalid Input Device Assigned");
        }
        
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
        InGamePlayerInput.actions["Pause"].started += OnGamePaused;

        // Movement seems unreliable when using events. Instead we will poll it
        MoveAction = InGamePlayerInput.actions["Move"];
    }

    // Should be fine to have these be event based. Assumedly this should be called immediately when the button is pressed, so caching them shouldn't effect the order. 
    // Just don't use these as events outside of this script
    private void OnLightAction(CallbackContext Context) { UpdateCachedInput(EButtonInput.Light, Context.ReadValueAsButton()); }
    private void OnMediumAction(CallbackContext Context) { UpdateCachedInput(EButtonInput.Medium, Context.ReadValueAsButton()); }
    private void OnHeavyAction(CallbackContext Context) { UpdateCachedInput(EButtonInput.Heavy, Context.ReadValueAsButton()); }
    private void OnSpecialAction(CallbackContext Context) { UpdateCachedInput(EButtonInput.Special, Context.ReadValueAsButton()); }

    private void UpdateHorizontalInput(float XAxis)
    {
        int AxisVal = GetAxisFromPlayerInput(XAxis);
        if (AxisVal == 0)
        {
            UpdateCachedInput(EButtonInput.Right | EButtonInput.Left, false);
            return;
        }
        UpdateCachedInput(EButtonInput.Right, AxisVal > 0);
        UpdateCachedInput(EButtonInput.Left, AxisVal < 0);
    }

    private void UpdateVerticalInput(float YAxis)
    {
        int AxisVal = GetAxisFromPlayerInput(YAxis);
        if (AxisVal == 0)
        {
            UpdateCachedInput(EButtonInput.Up | EButtonInput.Down, false);
            return;
        }
        UpdateCachedInput(EButtonInput.Up, AxisVal > 0);
        UpdateCachedInput(EButtonInput.Down, AxisVal < 0);
    }

    private void OnGamePaused(CallbackContext Context)
    {
        ((EHLocalGameMode)EHGameInstance.Instance.GameMode).PauseGame();
    }
    #endregion input action events
}