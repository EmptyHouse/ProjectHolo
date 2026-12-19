using System.Collections;
using UnityEngine.Events;
using UnityEngine;
using EmptyHouseGames.ProjectHolo;
using UnityEngine.InputSystem;
using static UnityEngine.InputSystem.InputAction;

// Our UI controller strictly handles menus and does not need to be included in our Game Overseer tick. It is not
// vital that our UI Controller is persisted
public class EHUIController : MonoBehaviour
{
    private const string MoveActionName = "Move";
    private const string SubmitActionName = "Submit";
    private const string CancelActionName = "Cancel";
    private const string ConfirmActionName = "Confirm";
    private const string RebindActionName = "Rebind";
    private const string ResetDefaultsActionName = "ResetDefaults";
    
    [System.Serializable]
    private struct FUIButtonInput
    {
        public EUIButtonInput ButtonInput;
        public KeyCode PlayerKey;
    }

    public enum EUIButtonInput
    {
        Submit,
        Cancel,
        Confirm,
        Rebind,
        Credits,
        ResetDefaults,
        Size,
    }
    
    public int Index { get; set; }
    public InputDevice LastUsedDevice { get; private set; }
    
    private const float Joystick_Deadzone = .55f;

    public UnityAction<FVector2Int, int> OnDirectionalEvent;
    public UnityAction<EUIButtonInput, int> OnButtonPressedEvent;
    public UnityAction<EUIButtonInput, int> OnButtonReleasedEvent;

    public float DelayBeforeRepeat = .5f;
    public float TimeBetweenRepeat = .2f;
    private PlayerInput AssociatedPlayerInput;
    private InputAction JoystickAction;
    private Vector2Int CachedDirectionalInput;

    #region override methods
    private void Awake()
    {
        AssociatedPlayerInput = GetComponent<PlayerInput>();
        
    }

    private void Update()
    {
        UpdateJoystickDirection();
    }

    public bool InitializePlayerInput(InputDevice[] PlayerDevices)
    {
        if (PlayerDevices == null) return false;
        bool WasSwitched = AssociatedPlayerInput.SwitchCurrentControlScheme(PlayerDevices);
        InputAction SubmitAction = AssociatedPlayerInput.actions[SubmitActionName];
        SubmitAction.started += OnSubmitAction;
        SubmitAction.canceled += OnSubmitAction;

        InputAction CancelAction = AssociatedPlayerInput.actions[CancelActionName];
        CancelAction.started += OnCancelAction;
        CancelAction.canceled += OnCancelAction;

        InputAction ConfirmAction = AssociatedPlayerInput.actions[ConfirmActionName];
        ConfirmAction.started += OnConfirmAction;
        ConfirmAction.canceled += OnConfirmAction;

        InputAction RebindAction = AssociatedPlayerInput.actions[RebindActionName];
        RebindAction.started += OnRebindAction;
        RebindAction.canceled -= OnRebindAction;

        InputAction ResetDefaults = AssociatedPlayerInput.actions[ResetDefaultsActionName];
        ResetDefaults.started += OnResetDefaultsAction;
        ResetDefaults.canceled += OnResetDefaultsAction;

        InputAction CreditsAction = AssociatedPlayerInput.actions["Credits"];
        CreditsAction.started += OnCreditsButtonPressed;
        CreditsAction.canceled += OnCreditsButtonPressed;

        JoystickAction = AssociatedPlayerInput.actions[MoveActionName];
        enabled = true;
        return WasSwitched;
    }

    public void UninitializePlayerInput()
    {
        CachedDirectionalInput = Vector2Int.zero;
        InputAction SubmitAction = AssociatedPlayerInput.actions[SubmitActionName];
        SubmitAction.started -= OnSubmitAction;
        SubmitAction.canceled -= OnSubmitAction;

        InputAction CancelAction = AssociatedPlayerInput.actions[CancelActionName];
        CancelAction.started -= OnCancelAction;
        CancelAction.canceled -= OnCancelAction;

        InputAction ConfirmAction = AssociatedPlayerInput.actions[ConfirmActionName];
        ConfirmAction.started -= OnConfirmAction;
        ConfirmAction.canceled -= OnConfirmAction;

        InputAction RebindAction = AssociatedPlayerInput.actions[RebindActionName];
        RebindAction.started -= OnRebindAction;
        RebindAction.canceled -= OnRebindAction;
        
        InputAction CreditsAction = AssociatedPlayerInput.actions["Credits"];
        CreditsAction.started -= OnCreditsButtonPressed;
        CreditsAction.canceled -= OnCreditsButtonPressed;
        
        JoystickAction = null;
        enabled = false;

        // AssociatedPlayerInput.SwitchCurrentControlScheme(new InputDevice[]{});
    }

    private void UpdateJoystickDirection()
    {
        Vector2 CurrentDirection = JoystickAction.ReadValue<Vector2>();
        Vector2Int DirectionalInput = new Vector2Int(
            (int)Mathf.Sign(CurrentDirection.x) * (Mathf.Abs(CurrentDirection.x) > Joystick_Deadzone ? 1 : 0),
            (int)Mathf.Sign(CurrentDirection.y) * (Mathf.Abs(CurrentDirection.y) > Joystick_Deadzone ? 1 : 0));
        if (CachedDirectionalInput == DirectionalInput) return;
        Vector2Int PreviousInput = CachedDirectionalInput;
        CachedDirectionalInput = DirectionalInput;
        if (PreviousInput == Vector2Int.zero)
        {
            StartCoroutine(OnJoystickHeldCoroutine());
        }
    }

    public float GetXDirection() => CachedDirectionalInput.x;
    public float GetYDirection() => CachedDirectionalInput.y;

    public FVector2 GetDirectionalInput() => new FVector2(CachedDirectionalInput.x, CachedDirectionalInput.y);
    #endregion override methods
    
    #region button inputs
    private void OnSubmitAction(CallbackContext Context)
    {
        LastUsedDevice = Context.control.device;
        if (Context.ReadValueAsButton())
        {
            OnButtonPressedEvent?.Invoke(EUIButtonInput.Submit, Index);
        }
        else
        {
            OnButtonReleasedEvent?.Invoke(EUIButtonInput.Submit, Index);
        }
    }

    private void OnCancelAction(CallbackContext Context)
    {
        LastUsedDevice = Context.control.device;
        if (Context.ReadValueAsButton())
        {
            OnButtonPressedEvent?.Invoke(EUIButtonInput.Cancel, Index);
        }
        else
        {
            OnButtonReleasedEvent?.Invoke(EUIButtonInput.Cancel, Index);
        }
    }

    private void OnConfirmAction(CallbackContext Context)
    {
        LastUsedDevice = Context.control.device;
        if (Context.ReadValueAsButton())
        {
            OnButtonPressedEvent?.Invoke(EUIButtonInput.Confirm, Index);
        }
        else
        {
            OnButtonReleasedEvent?.Invoke(EUIButtonInput.Confirm, Index);
        }
    }

    private void OnRebindAction(CallbackContext Context)
    {
        LastUsedDevice = Context.control.device;
        if (Context.ReadValueAsButton())
        {
            OnButtonPressedEvent?.Invoke(EUIButtonInput.Rebind, Index);
        }
        else
        {
            OnButtonReleasedEvent?.Invoke(EUIButtonInput.Rebind, Index);
        }
    }

    private void OnResetDefaultsAction(CallbackContext Context)
    {
        LastUsedDevice = Context.control.device;
        if (Context.ReadValueAsButton())
        {
            OnButtonPressedEvent?.Invoke(EUIButtonInput.ResetDefaults, Index);
        }
        else
        {
            OnButtonReleasedEvent?.Invoke(EUIButtonInput.ResetDefaults, Index);
        }
    }

    private void OnCreditsButtonPressed(CallbackContext Context)
    {
        LastUsedDevice = Context.control.device;
        if (Context.ReadValueAsButton())
        {
            OnButtonPressedEvent?.Invoke(EUIButtonInput.Credits, Index);
        }
        else
        {
            OnButtonReleasedEvent?.Invoke(EUIButtonInput.Credits, Index);
        }
    }
    #endregion button inputs
    
    private IEnumerator OnJoystickHeldCoroutine()
    {
        Vector2Int InitialInput = CachedDirectionalInput;
        OnDirectionalEvent?.Invoke(CachedDirectionalInput, Index);
        yield return null;
        float TimeThatHasPassed = 0;
        while (InitialInput == CachedDirectionalInput && TimeThatHasPassed < DelayBeforeRepeat)
        {
            yield return null;
            TimeThatHasPassed += Time.unscaledDeltaTime; // Menus also work while a replay is paused
        }

        if (InitialInput == CachedDirectionalInput)
        {
            OnDirectionalEvent.Invoke(CachedDirectionalInput, Index);
        }
        
        TimeThatHasPassed -= DelayBeforeRepeat;
        while (InitialInput == CachedDirectionalInput)
        {
            if (TimeThatHasPassed >= TimeBetweenRepeat)
            {
                TimeThatHasPassed -= TimeBetweenRepeat;
                OnDirectionalEvent.Invoke(CachedDirectionalInput, Index);
            }

            TimeThatHasPassed += Time.unscaledDeltaTime; // Menus also work while a replay is paused
            yield return null;
        }
        
        if (CachedDirectionalInput != Vector2Int.zero)
        {
            StartCoroutine(OnJoystickHeldCoroutine());
        }
        else
        {
            OnDirectionalEvent?.Invoke(FVector2Int.Zero, Index);
        }
    }
}
