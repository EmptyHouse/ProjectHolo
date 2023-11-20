using System;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Events;

public class EHUIControllerBindingScreen : MonoBehaviour
{
    private enum EControllerBindState
    {
        Idle,
        ConfigureAll,
    }

    public UnityAction<int> OnRebindScreenClosed;
    
    [SerializeField]
    private List<EHUIControllerBind> ControllerBinds;
    [SerializeField] 
    private EHUIControlRebindPopup PopupBindingScreen;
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

    private void InitializeGameInput(int PlayerIndex)
    {
        GameInput = new HoloGameInput();
        EHGameUserSettings Settings = EHGameInstance.Instance.GetGameUserSettings();
        Dictionary<string, string> AltBindings = Settings.GetPlayerGamepadInputBindings(AssociatedController.Index);
        foreach (var KeyValueAltBinding in AltBindings)
        {
            GameInput.FindAction(KeyValueAltBinding.Key).ApplyBindingOverride(KeyValueAltBinding.Value);
        }
    }

    public void OpenControllerRebindingScreen(EHUIController Controller)
    {
        gameObject.SetActive(true);
        AssociatedController = Controller;
        if (GameInput == null)
        {
            InitializeGameInput(Controller.Index);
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
        OnRebindScreenClosed?.Invoke(AssociatedController.Index);
    }

    public void OpenKeyRebindPopup(int Index)
    {
        EHUIControllerBind ControllerBind = ControllerBinds[Index];
        PopupBindingScreen.gameObject.SetActive(true);
        PopupBindingScreen.OpenUIRebindPopup(AssociatedController.Index, ControllerBind);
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
        ConfigureAllInputsIndex = 0;
        OpenKeyRebindPopup(ConfigureAllInputsIndex);
    }

    public void SaveKeybinds()
    {
        Dictionary<string, string> AltKeybinds = new Dictionary<string, string>();
        foreach (EHUIControllerBind Keybind in ControllerBinds)
        {
            InputAction Action = Keybind.GetInputAction();
            AltKeybinds.Add(Action.name, Action.bindings[0].effectivePath);
        }

        EHGameUserSettings Settings = EHGameInstance.Instance.GetGameUserSettings();
        Settings.SetPlayerGamepadInputBindings(AltKeybinds, AssociatedController.Index);
    }

    public void ResetToDefaults()
    {
        foreach (EHUIControllerBind Keybind in ControllerBinds)
        {
            InputAction Action = Keybind.GetInputAction();
            Keybind.GetInputAction().RemoveBindingOverride(0);
            Keybind.UpdateBindingUI();
        }
        SaveKeybinds();
    }
}
