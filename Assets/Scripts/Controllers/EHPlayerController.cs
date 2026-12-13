using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo.Managers;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.InputSystem.InputAction;

namespace EmptyHouseGames.ProjectHolo.Controllers
{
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
        private const string TrainingResetName = "TrainingReset";
        private const string MoveActionName = "Move";
        private const string DashActionName = "Dash";
        private const string GrabActionName = "Grab";
        private const string BurstActionName = "Burst";
    
        // The delay between pressing an input and the action being performed
        // Important for rollback to so that we have a buffer between inputs
        private const int BUTTON_INPUT_DELAY = 3;

        private const float JoystickThreshold = .45f;
        protected HoloGameInput InGamePlayerInput;

        // Since this is on an event system we will cache the values and update on every tick to the base controller
        private InputAction MoveInputAction;
        protected EButtonInput CachedButtonInput;
        private EButtonInput ClearNextFrame;
        private EButtonInput ClearThisFrame;
    
        #region monobehaivour methods
        protected virtual void Start()
        {
            InitializePlayerInputs();
        }

        private void OnDestroy()
        {
            UninitializePlayerInputs();
            InGamePlayerInput.Dispose();
        }

        #endregion monobehaviour methods

        #region override methods
        protected override EButtonInput GetCurrentInputState()
        {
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
            InGamePlayerInput = new HoloGameInput();
            EHGameUserSettings Settings = EHGameInstance.Instance.GetGameUserSettings();
            int PlayerMappingIndex = -1;
            if (!EHGameInstance.Instance.IsGameModeTypeSelected(EGameModeType.Networked))
            {
                PlayerMappingIndex = PlayerNum - 1;
            }
        
            InputDevice PlayerDevice = PlayerNum == 1
                ? EHGameInstance.Instance.Player1InputDevice
                : EHGameInstance.Instance.Player2InputDevice;
            foreach (var KeybindData in Settings.GetPlayerGamepadInputBindings(PlayerMappingIndex))
            {
                InGamePlayerInput.FindAction(KeybindData.ActionName).ApplyBindingOverride(KeybindData.BindingIndex, KeybindData.KeybindPath);
            }
            List<InputDevice> DeviceList = new List<InputDevice>();
            if (PlayerDevice != null) DeviceList.Add(PlayerDevice);
            InGamePlayerInput.devices = DeviceList.ToArray();
            InGamePlayerInput.Enable();
        
            InputAction LightAction = InGamePlayerInput.FindAction(LightActionName, true);
            LightAction.started += OnLightAction;
            LightAction.canceled += OnLightAction;
            InputAction MediumAction = InGamePlayerInput.FindAction(MediumActionName, true);
            MediumAction.started += OnMediumAction;
            MediumAction.canceled += OnMediumAction;
            InputAction HeavyAction = InGamePlayerInput.FindAction(HeavyActionName, true);
            HeavyAction.started += OnHeavyAction;
            HeavyAction.canceled += OnHeavyAction;
            InputAction SpecialAction = InGamePlayerInput.FindAction(SpecialActionName, true);
            SpecialAction.started += OnSpecialAction;
            SpecialAction.canceled += OnSpecialAction;
            InGamePlayerInput.FindAction(PauseActionName).started += OnGamePausePressed;
            InputAction DashAction = InGamePlayerInput.FindAction(DashActionName, true);
            DashAction.started += OnDashActionPressed;
            InputAction GrabAction = InGamePlayerInput.FindAction(GrabActionName, true);
            GrabAction.started += OnGrabActionPressed;
            InputAction BurstAction = InGamePlayerInput.FindAction(BurstActionName, true);
            BurstAction.started += OnBurstActionPressed;
            InputAction MoveAction = InGamePlayerInput.FindAction(MoveActionName);
            MoveAction.performed += OnMoveAction;
            MoveAction.canceled += OnMoveAction;
        
            // Movement seems unreliable when using events. Instead we will poll it
            MoveInputAction = InGamePlayerInput.FindAction(MoveActionName, true);
        }

        protected virtual void UninitializePlayerInputs()
        {
            if (InGamePlayerInput != null)
            {
                InputAction LightAction = InGamePlayerInput.FindAction(LightActionName);
                LightAction.started -= OnLightAction;
                LightAction.canceled -= OnLightAction;
                InputAction MediumAction = InGamePlayerInput.FindAction(MediumActionName);
                MediumAction.started -= OnMediumAction;
                MediumAction.canceled -= OnMediumAction;
                InputAction HeavyAction = InGamePlayerInput.FindAction(HeavyActionName);
                HeavyAction.started -= OnHeavyAction;
                HeavyAction.canceled -= OnHeavyAction;
                InputAction SpecialAction = InGamePlayerInput.FindAction(SpecialActionName);
                SpecialAction.started -= OnSpecialAction;
                SpecialAction.canceled -= OnSpecialAction;
                InputAction DashAction = InGamePlayerInput.FindAction(DashActionName);
                DashAction.started -= OnDashActionPressed;
                InputAction GrabAction = InGamePlayerInput.FindAction(GrabActionName);
                GrabAction.started -= OnGrabActionPressed;
                InputAction BurstAction = InGamePlayerInput.FindAction(BurstActionName);
                BurstAction.started -= OnBurstActionPressed;
                InputAction MoveAction = InGamePlayerInput.FindAction(MoveActionName);
                MoveAction.performed -= OnMoveAction;
                MoveAction.canceled -= OnMoveAction;
                InGamePlayerInput.FindAction(PauseActionName).started -= OnGamePausePressed;
            }
        }

        // Should be fine to have these be event based. Assumedly this should be called immediately when the button is pressed, so caching them shouldn't effect the order. 
        // Just don't use these as events outside of this script
        private void OnMoveAction(CallbackContext Context)
        {
            Vector2 MovementDirection = Context.ReadValue<Vector2>();
            UpdateHorizontalInput(MovementDirection.x);
            UpdateVerticalInput(MovementDirection.y);
        }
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

        private void OnBurstActionPressed(CallbackContext Context)
        {
            EButtonInput BurstInput = EButtonInput.Light | EButtonInput.Medium | EButtonInput.Heavy | EButtonInput.Special;
            UpdateCachedInput(BurstInput, true);
            ClearNextFrame |= BurstInput;
        }

        private void OnGamePausePressed(CallbackContext Context)
        {
            if (Context.ReadValueAsButton())
            {
                ((EHLocalGameMode)EHGameInstance.Instance.GameMode).PauseGame(PlayerNum);
            }
        }
        #endregion input action events
    }
}