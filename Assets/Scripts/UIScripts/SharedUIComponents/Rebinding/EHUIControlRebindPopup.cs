using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class EHUIControlRebindPopup : MonoBehaviour
{
    private EHUIControllerBindingScreen AssociatedBindingScreen;
    [SerializeField]
    private EHLocalizedTextComponent RebindInputText;
    private InputDevice CachedDevice;
    private InputAction ActionToBind;
    private bool IsBlocked;
    private InputControl LastControlPressed;
    private InputActionRebindingExtensions.RebindingOperation rebind;

    private void Awake()
    {
        AssociatedBindingScreen = GetComponentInParent<EHUIControllerBindingScreen>();
    }

    private void OnDestroy()
    {
        if (rebind != null)
            rebind.Dispose();
    }

    public void OpenUIRebindPopup(int PlayerIndex, EHUIControllerBind Asset)
    {
        ActionToBind = Asset.GetInputAction();
        StartCoroutine(BlockForOneFrame());
        CachedDevice = EHGameInstance.Instance.GetPlayerInputDeviceByIndex(PlayerIndex);
        RebindInputText.SetText(Asset.GetButtonText());
    }

    private void CloseUIRebindPopup()
    {
        IsBlocked = true;
        AssociatedBindingScreen.CloseRebindPopup();
    }

    private void DoRebind(InputAction Action, int BindingIndex)
    {
        if (Action == null || BindingIndex < 0) return;
        if (rebind != null) rebind.Dispose();
        rebind = Action.PerformInteractiveRebinding(BindingIndex);
        rebind.OnComplete(operation =>
        {
            if (operation.selectedControl.device == CachedDevice)
            {
                InputControl NewControl = operation.selectedControl;
                if (NewControl != LastControlPressed)
                {
                    LastControlPressed = NewControl;
                    if (Action.bindings[0].effectivePath.Contains("<Gamepad>"))
                    {
                        operation.Dispose();
                        CloseUIRebindPopup();
                    }
                    else
                    {
                        DoRebind(Action, BindingIndex);
                    }
                }
                else
                {
                    DoRebind(Action, BindingIndex);
                }
            }
            else
            {
                DoRebind(Action, BindingIndex);
            }
            if (!Application.isPlaying)
            {
                operation.Dispose();
            }
        });

        rebind.OnCancel(Operation =>
        {
            Operation.Dispose();
            CloseUIRebindPopup();
        });

        rebind = rebind.WithCancelingThrough("<Gamepad>/start")
            .WithControlsExcluding("<Gamepad>/leftStick")
            .WithControlsExcluding("<Gamepad>/rightStick")
            .WithControlsExcluding("<Gamepad>/dpad")
            .WithControlsExcluding("<Gamepad>/select");
        IsBlocked = true;
        rebind.Start();
    }

    private IEnumerator BlockForOneFrame()
    {
        yield return null;
        yield return null;
        IsBlocked = false;
        DoRebind(ActionToBind, 0);
    }
}
