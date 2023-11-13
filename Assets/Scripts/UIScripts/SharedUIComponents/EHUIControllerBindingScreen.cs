using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class EHUIControllerBindingScreen : MonoBehaviour
{
    [SerializeField]
    private Animator ControllerBindingAnimator;
    [SerializeField]
    private List<EHUIControllerBind> ControllerBinds;
    private InputDevice AssociatedInputDevice;
    private EControllerType ControllerType;
    private int PlayerIndex;
    
    public void OpenControllerRebindingScreen(int PlayerIndex)
    {
        InputDevice Device = PlayerIndex == 1 ? EHGameInstance.Instance.Player2InputDevice : EHGameInstance.Instance.Player1InputDevice;
        this.PlayerIndex = PlayerIndex;
        SetAssociatedInputDevice(Device);
    }
    
    public void SetAssociatedInputDevice(InputDevice Device)
    {
        AssociatedInputDevice = Device;
        
    }

    public void ConfigureAllInputs()
    {
        
    }

    public void SaveKeybinds()
    {
        
    }

    public void ResetToDefaults()
    {
        
    }
}
