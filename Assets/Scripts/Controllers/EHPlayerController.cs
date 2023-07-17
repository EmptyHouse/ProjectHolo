using System;
using System.Collections;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo.CharacterComponent;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.InputSystem.InputAction;


/// <summary>
/// This is our human input controller script. Nothing in this script will need to be rolledback
/// All player controllers should be local, therefore should not change based on the state of the game 
/// </summary>
public class EHPlayerController : EHBaseController
{
    private const string LightActionName = "Light";
    private const string MediumActionName = "Medium";
    private const string HeavyActionName = "Heavy";
    private const string SpecialActionName = "Special";
    private const string PauseActionName = "Pause";
    private const string MoveActionName = "Move";
    private const string DashActionName = "Dash";
    private const string GrabActionName = "Grab";
    
    
    // The delay between pressing an input and the action being performed
    // Important for rollback to so that we have a buffer between inputs
    private const int BUTTON_INPUT_DELAY = 3;

    private const float JoystickThreshold = .45f;
    protected PlayerInput InGamePlayerInput;

    // Since this is on an event system we will cache the values and update on every tick to the base controller
    private InputAction MoveInputAction;
    private EButtonInput CachedButtonInput;
    private EButtonInput ClearNextFrame;
    private EButtonInput ClearThisFrame;
    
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

    private void OnDestroy()
    {
        UninitializePlayerInputs();
    }

    #endregion monobehaviour methods

    #region override methods
    protected override EButtonInput GetCurrentInputState()
    {
        Vector2 PlayerAxis = MoveInputAction.ReadValue<Vector2>();
        UpdateHorizontalInput(PlayerAxis.x);
        UpdateVerticalInput(PlayerAxis.y);
        
        if (ClearThisFrame != EButtonInput.None)
        {
            UpdateCachedInput(ClearThisFrame, false);
            ClearThisFrame = EButtonInput.None;
        }

        if (ClearNextFrame != EButtonInput.None)
        {
            ClearThisFrame = ClearNextFrame;
            ClearNextFrame = EButtonInput.None;
        }
        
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
    protected virtual void InitializePlayerInputs()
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
        InputAction LightAction = InGamePlayerInput.actions[LightActionName];
        LightAction.started += OnLightAction;
        LightAction.canceled += OnLightAction;
        InputAction MediumAction = InGamePlayerInput.actions[MediumActionName];
        MediumAction.started += OnMediumAction;
        MediumAction.canceled += OnMediumAction;
        InputAction HeavyAction = InGamePlayerInput.actions[HeavyActionName];
        HeavyAction.started += OnHeavyAction;
        HeavyAction.canceled += OnHeavyAction;
        InputAction SpecialAction = InGamePlayerInput.actions[SpecialActionName];
        SpecialAction.started += OnSpecialAction;
        SpecialAction.canceled += OnSpecialAction;
        InGamePlayerInput.actions[PauseActionName].started += OnGamePaused;
        InputAction DashAction = InGamePlayerInput.actions[DashActionName];
        DashAction.started += OnDashActionPressed;
        InputAction GrabAction = InGamePlayerInput.actions[GrabActionName];
        GrabAction.started += OnGrabActionPressed;
        
        // Movement seems unreliable when using events. Instead we will poll it
        MoveInputAction = InGamePlayerInput.actions[MoveActionName];
    }

    private void UninitializePlayerInputs()
    {
        if (InGamePlayerInput)
        {
            InputAction LightAction = InGamePlayerInput.actions[LightActionName];
            LightAction.started -= OnLightAction;
            LightAction.canceled -= OnLightAction;
            InputAction MediumAction = InGamePlayerInput.actions[MediumActionName];
            MediumAction.started -= OnMediumAction;
            MediumAction.canceled -= OnMediumAction;
            InputAction HeavyAction = InGamePlayerInput.actions[HeavyActionName];
            HeavyAction.started -= OnHeavyAction;
            HeavyAction.canceled -= OnHeavyAction;
            InputAction SpecialAction = InGamePlayerInput.actions[SpecialActionName];
            SpecialAction.started -= OnSpecialAction;
            SpecialAction.canceled -= OnSpecialAction;
            InputAction DashAction = InGamePlayerInput.actions[DashActionName];
            DashAction.started -= OnDashActionPressed;
            InputAction GrabAction = InGamePlayerInput.actions[GrabActionName];
            GrabAction.started -= OnGrabActionPressed;
            InGamePlayerInput.actions[PauseActionName].started -= OnGamePaused;
        }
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

    private void OnDashActionPressed(CallbackContext Context)
    {
        EButtonInput DashInput = EButtonInput.Medium | EButtonInput.Heavy;
        UpdateCachedInput(DashInput, true);
        ClearNextFrame |= DashInput;
    }

    private void OnGrabActionPressed(CallbackContext context)
    {
        EButtonInput GrabInput = EButtonInput.Light | EButtonInput.Special;
        UpdateCachedInput(GrabInput, true);
        ClearNextFrame |= GrabInput;
    }

    private void OnGamePaused(CallbackContext Context)
    {
        if (Context.ReadValueAsButton())
        {
            ((EHLocalGameMode)EHGameInstance.Instance.GameMode).PauseGame();
        }
    }
    #endregion input action events
}