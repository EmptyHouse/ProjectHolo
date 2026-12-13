using System;
using System.Collections;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.XInput;
using UnityEngine.UI;

namespace EmptyHouseGames.ProjectHolo.UI.Shared
{
    public class EHUIInputKey : MonoBehaviour
    {
        [SerializeField] 
        private int DefaultPlayerIndex = -1;
        [SerializeField] 
        private InputActionReference DefaultBinding;
        [SerializeField] 
        private Image KeybindImage;
        [SerializeField]
        private TMP_Text Text;

        [SerializeField]
        private Sprite DefaultSprite;
        [SerializeField]
        private bool HideIfDefaultControllerNull;
        private EControllerType ControllerType;

        public void Awake()
        {
            if (DefaultPlayerIndex >= 0)
            {
                SetControllerTypeByPlayerIndex(DefaultPlayerIndex);
            }
            if (DefaultBinding != null)
            {
                SetAction(DefaultBinding);
            }
            if (HideIfDefaultControllerNull &&
                EHGameInstance.Instance.GetPlayerInputDeviceByIndex(DefaultPlayerIndex) == null)
            {
                transform.parent.gameObject.SetActive(false);
            }
        }

        public void SetControllerTypeByPlayerIndex(int PlayerIndex)
        {
            InputDevice Device = PlayerIndex == 1 ? EHGameInstance.Instance.Player2InputDevice : EHGameInstance.Instance.Player1InputDevice;
            if (Device == null)
            {
                ControllerType = EControllerType.Default;
                return;
            }
        
            if (Device is XInputController)
            {
                ControllerType = EControllerType.Xbox;
            }
            else if (Device is DualShockGamepad)
            {
                ControllerType = EControllerType.PlayStation;
            }
            else if (Device is Keyboard)
            {
                ControllerType = EControllerType.Keyboard;
            }
            // for now we will not allow keyboard rebinding
            else
            {
                ControllerType = EControllerType.Default;
            }

            if (DefaultBinding)
            {
                SetAction(DefaultBinding);
            }
        }

        public void SetAction(InputAction Action)
        {
            if (Action == null)
            {
                return;
            }
            SetKeyBind(Action.bindings[ControllerType != EControllerType.Keyboard ? 0 : 1]);
        }
    
        private void SetKeyBind(InputBinding Keybind)
        {
            Text.text = "";
            EHInputBindingTable BindingTable = EHGameInstance.Instance.DataTableManager.GetInputBindingTable();
            EHInputBindingRow InputBindingRow = BindingTable.GetInputByPath(Keybind.effectivePath);
            if (ControllerType == EControllerType.Keyboard)
            {
                string[] splitText = Keybind.effectivePath.Split("/");
                if (splitText.Length > 0)
                {
                    KeybindImage.sprite = DefaultSprite;
                    string keyName = splitText[^1];
                    if (keyName == "comma") keyName = ",";
                    if (keyName == "period") keyName = ".";
                    Text.text = keyName.ToUpper();
                
                }
                return;
            }

            if (InputBindingRow == null) return;
        
            Sprite ButtonSprite = InputBindingRow.GetSpriteByType(ControllerType);
            KeybindImage.sprite = ButtonSprite;
        }
    
    }
}