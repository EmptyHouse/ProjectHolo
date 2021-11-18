using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.InputSystem.InputAction;

public class EHPlayerController : EHBaseController, ITickable
{
    public const float JoystickThreshold = .45f;
    private PlayerInput InGamePlayerInput;

    // NOTE: This will need to be moved to a scriptable object later. Assign a scriptable object to indicate what buttons the player will be using
    protected byte PlayerNum = 1;
    // Since this is on an event system we will cache the values and update on every tick to the base controller

    private InputAction LightAction;
    private InputAction MediumAction;
    private InputAction HeavyAction;
    private InputAction SpecialAction;
    private InputAction MoveAction;
    private EButtonInput CachedButtonInput;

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
        SetCurrentInputState(CachedButtonInput);
        Vector2 PlayerAxis = MoveAction.ReadValue<Vector2>();
        SetHorizontalAxis(GetAxisFromPlayerInput(PlayerAxis.x));
        SetVerticalAxis(GetAxisFromPlayerInput(PlayerAxis.y));
        EHDebugUI.Instance.PrintMessage(PlayerAxis.ToString());
        base.UpdateControllerState();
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
        LightAction = InGamePlayerInput.actions["Light"];
        LightAction.started += OnLightAction;
        LightAction.canceled += OnLightAction;
        MediumAction = InGamePlayerInput.actions["Medium"];
        MediumAction.started += OnMediumAction;
        MediumAction.canceled += OnMediumAction;
        HeavyAction = InGamePlayerInput.actions["Heavy"];
        HeavyAction.started += OnHeavyAction;
        HeavyAction.canceled += OnHeavyAction;
        SpecialAction = InGamePlayerInput.actions["Special"];
        SpecialAction.started += OnSpecialAction;
        SpecialAction.canceled += OnSpecialAction;
        MoveAction = InGamePlayerInput.actions["Move"];
    }

    private void OnLightAction(CallbackContext Context) { UpdateCachedInput(EButtonInput.Light, Context.ReadValueAsButton()); }
    private void OnMediumAction(CallbackContext Context) { UpdateCachedInput(EButtonInput.Medium, Context.ReadValueAsButton()); }
    private void OnHeavyAction(CallbackContext Context) { UpdateCachedInput(EButtonInput.Heavy, Context.ReadValueAsButton()); }
    private void OnSpecialAction(CallbackContext Context) { UpdateCachedInput(EButtonInput.Special, Context.ReadValueAsButton()); }
    #endregion input action events
}