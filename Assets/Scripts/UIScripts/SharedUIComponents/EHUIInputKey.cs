using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class EHUIInputKey : MonoBehaviour
{
    [SerializeField] 
    private int DefaultPlayerIndex = -1;
    [SerializeField] 
    private Image KeybindImage;
    [SerializeField]
    private TMP_Text Text;

    [SerializeField]
    private Sprite DefaultSprite;
    private EControllerType ControllerType;

    public void Start()
    {
        if (DefaultPlayerIndex < 0) return;
        SetControllerTypeByPlayerIndex(DefaultPlayerIndex);
    }

    public void SetControllerTypeByPlayerIndex(int PlayerIndex)
    {
        InputDevice Device = PlayerIndex == 1 ? EHGameInstance.Instance.Player2InputDevice : EHGameInstance.Instance.Player1InputDevice;
        if (Device == null)
        {
            ControllerType = EControllerType.Default;
            return;
        }
        
        string displayName = Device.displayName.ToLower();
        if (displayName.Contains("xbox"))
        {
            ControllerType = EControllerType.Xbox;
        }
        else if (displayName.Contains("playstation"))
        {
            ControllerType = EControllerType.PlayStation;
        }
        // for now we will not allow keyboard rebinding
        else
        {
            ControllerType = EControllerType.Default;
        }
    }
    
    public void SetKeyBind(InputControl Keybind)
    {
        Text.text = "";
        EHInputBindingTable BindingTable = EHGameInstance.Instance.DataTableManager.GetInputBindingTable();
        EHInputBindingRow InputBindingRow = BindingTable.GetInputByPath(Keybind.path);
        if (InputBindingRow == null)
        {
            KeybindImage.sprite = DefaultSprite;
            Text.text = Keybind.displayName;
        }
        Sprite ButtonSprite = InputBindingRow.GetSpriteByType(ControllerType);
        KeybindImage.sprite = ButtonSprite;
    }
    
}
