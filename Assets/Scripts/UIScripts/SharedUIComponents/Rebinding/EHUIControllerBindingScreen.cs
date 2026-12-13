using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo.Managers;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Events;

namespace EmptyHouseGames.ProjectHolo.UI.Shared
{
    public class EHUIControllerBindingScreen : MonoBehaviour
    {
        private enum EControllerBindState
        {
            Idle,
            ConfigureAll,
        }

        public UnityAction<int> OnRebindScreenClosed;
        [SerializeField] private List<EHUIControllerBind> ControllerBinds;
        [SerializeField] private EHUIControlRebindPopup PopupBindingScreen;
        [SerializeField] private bool IsOnlineConfig;
        private InputDevice AssociatedInputDevice;
        private EControllerType ControllerType;
        private FVector2Int PreviousInput;
        private int ConfigureAllInputsIndex = -1;
        private EControllerBindState CurrentState;
        private EHUIController AssociatedController;
        private HoloGameInput GameInput;

        private void OnDestroy()
        {
            GameInput?.Dispose();
        }

        private void InitializeGameInput()
        {
            GameInput = new HoloGameInput();
            EHGameUserSettings Settings = EHGameInstance.Instance.GetGameUserSettings();
            List<FKeybindData> AltBindings = Settings.GetPlayerGamepadInputBindings(GetKeybindPlayerIndex());
            foreach (var KeybindData in AltBindings)
            {
                GameInput.FindAction(KeybindData.ActionName)
                    .ApplyBindingOverride(KeybindData.BindingIndex, KeybindData.KeybindPath);
            }
        }

        public void OpenControllerRebindingScreen(EHUIController Controller)
        {
            gameObject.SetActive(true);
            AssociatedController = Controller;
            if (GameInput == null)
            {
                InitializeGameInput();
                foreach (var Keybind in ControllerBinds)
                {
                    Keybind.SetUpInputAction(GameInput);
                }
            }
            BindPlayerInput(true);
            ConfigureAllInputsIndex = -1;
            foreach (EHUIControllerBind KeyBind in ControllerBinds)
            {
                KeyBind.UpdateBindingUI();
            }
        }

        private void CloseControllerRebindScreen()
        {
            BindPlayerInput(false);
            gameObject.SetActive(false);
            OnRebindScreenClosed?.Invoke(GetKeybindPlayerIndex());
        }

        public void OpenKeyRebindPopup(int Index)
        {
            EHUIControllerBind ControllerBind = ControllerBinds[Index];
            PopupBindingScreen.gameObject.SetActive(true);
            PopupBindingScreen.OpenUIRebindPopup(GetKeybindPlayerIndex(), ControllerBind, GetKeybindIndex());
            CurrentState = EControllerBindState.ConfigureAll;
        }

        public void CloseRebindPopup()
        {
            PopupBindingScreen.gameObject.SetActive(false);
            if (ConfigureAllInputsIndex >= 0)
            {
                ControllerBinds[ConfigureAllInputsIndex].UpdateBindingUI();
                ConfigureAllInputsIndex++;
                if (ConfigureAllInputsIndex >= ControllerBinds.Count)
                {
                    ConfigureAllInputsIndex = -1;
                    CurrentState = EControllerBindState.Idle;
                    SaveKeybinds();
                    return;
                }
                OpenKeyRebindPopup(ConfigureAllInputsIndex);
                return;
            }
            SaveKeybinds();
            ConfigureAllInputsIndex = -1;
            CurrentState = EControllerBindState.Idle;
        }

        private void OnButtonPressedEvent(EHUIController.EUIButtonInput ButtonInput, int PlayerIndex)
        {
            switch (ButtonInput)
            {
                case EHUIController.EUIButtonInput.Cancel:
                    OnCancelButtonPressed();
                    return;
                case EHUIController.EUIButtonInput.Rebind:
                    OnRebindButtonPressed();
                    return;
                case EHUIController.EUIButtonInput.ResetDefaults:
                    OnResetDefaultsPressed();
                    return;
            }
        }

        private void OnAcceptButtonPressed()
        {
        
        }

        private void OnCancelButtonPressed()
        {
            switch (CurrentState)
            {
                case EControllerBindState.Idle:
                    CloseControllerRebindScreen();
                    return;
                case EControllerBindState.ConfigureAll:
                
                    return;
            }
        }

        private void OnRebindButtonPressed()
        {
            switch (CurrentState)
            {
                case EControllerBindState.Idle:
                    ConfigureAllInputs();
                    return;
            }
        }

        private void OnResetDefaultsPressed()
        {
            switch (CurrentState)
            {
                case EControllerBindState.Idle:
                    ResetToDefaults();
                    return;
            }
        }

        public void BindPlayerInput(bool BindInput)
        {
            if (BindInput)
            {
                AssociatedController.OnButtonPressedEvent += OnButtonPressedEvent;
            }
            else
            {
                AssociatedController.OnButtonPressedEvent -= OnButtonPressedEvent;
            }
        }

        public void ConfigureAllInputs()
        {
            // If we are using a keyboard we can allow users to change their movement inputs
            ConfigureAllInputsIndex = EHGameInstance.Instance.GetPlayerInputDeviceByIndex(GetKeybindPlayerIndex()) is Keyboard ? 0 : 4;
            OpenKeyRebindPopup(ConfigureAllInputsIndex);
        }

        public void SaveKeybinds()
        {
            List<FKeybindData> AltKeybinds = new List<FKeybindData>();
            foreach (EHUIControllerBind Keybind in ControllerBinds)
            {
                InputAction Action = Keybind.GetInputAction();
                int BindingIndex = Keybind.GetBindingIndex() == 0 ? GetKeybindIndex() : Keybind.GetBindingIndex();
                FKeybindData KeybindData = new FKeybindData()
                {
                    ActionName = Action.name,
                    BindingIndex = BindingIndex,
                    KeybindPath = Action.bindings[BindingIndex].effectivePath
                };
                AltKeybinds.Add(KeybindData);
            }

            EHGameUserSettings Settings = EHGameInstance.Instance.GetGameUserSettings();
            Settings.SetPlayerGamepadInputBindings(AltKeybinds, GetKeybindPlayerIndex());
        }

        public void ResetToDefaults()
        {
            foreach (EHUIControllerBind Keybind in ControllerBinds)
            {
                InputAction Action = Keybind.GetInputAction();
                Keybind.GetInputAction().RemoveBindingOverride(GetKeybindIndex());
                Keybind.UpdateBindingUI();
            }
            SaveKeybinds();
        }

        private int GetKeybindIndex()
        {
            return EHGameInstance.Instance.GetPlayerInputDeviceByIndex(GetKeybindPlayerIndex()) is Keyboard ? 1 : 0;
        }

        private int GetKeybindPlayerIndex()
        {
            return IsOnlineConfig ? -1 : AssociatedController.Index;
        }
    }
}