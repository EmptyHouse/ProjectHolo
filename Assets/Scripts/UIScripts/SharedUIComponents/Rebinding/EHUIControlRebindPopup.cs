using System.Collections;
using EmptyHouseGames.ProjectHolo.Managers;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EmptyHouseGames.ProjectHolo.UI.Shared
{
    public class EHUIControlRebindPopup : MonoBehaviour
    {
        private EHUIControllerBindingScreen AssociatedBindingScreen;
        [SerializeField]
        private EHLocalizedTextComponent RebindInputText;
        private InputDevice CachedDevice;
        private InputAction ActionToBind;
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

        public void OpenUIRebindPopup(int PlayerIndex, EHUIControllerBind Asset, int BindingIndex)
        {
            ActionToBind = Asset.GetInputAction();
            CachedDevice = EHGameInstance.Instance.GetPlayerInputDeviceByIndex(PlayerIndex);
            RebindInputText.SetText(Asset.GetButtonText());
            int SelectedBinding = Asset.GetBindingIndex();
            StartCoroutine(BlockForOneFrame(SelectedBinding > 0 ? SelectedBinding : BindingIndex));
        }

        private void CloseUIRebindPopup()
        {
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
                        if (CachedDevice is Keyboard || Action.bindings[0].effectivePath.Contains("<Gamepad>"))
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
                .WithCancelingThrough("<Keyboard>/escape")
                .WithControlsExcluding("<Keyboard>/enter")
                .WithControlsExcluding("<Gamepad>/leftStick")
                .WithControlsExcluding("<Gamepad>/rightStick")
                .WithControlsExcluding("<Gamepad>/dpad")
                .WithControlsExcluding("<Gamepad>/select");
            rebind.Start();
        }

        private IEnumerator BlockForOneFrame(int BindingIndex)
        {
            yield return null;
            yield return null;
            DoRebind(ActionToBind, BindingIndex);
        }
    }
}