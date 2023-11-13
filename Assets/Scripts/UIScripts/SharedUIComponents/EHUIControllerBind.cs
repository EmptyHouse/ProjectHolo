using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class EHUIControllerBind : EHButton
{
    [SerializeField] 
    private InputActionReference ActionToBind;

    [SerializeField]
    private int SelectedBinding;

    [SerializeField]
    private InputBinding.DisplayStringOptions DisplayOptions;

    [Header("Binding Info")] 
    [SerializeField]
    private InputBinding Binding;

    private int BindingIndex;
    private string ActionName;

    [Header("UI Components")] 
    [SerializeField]
    private EHLocalizedTextComponent ButtonNameText;

    protected override void OnValidate()
    {
        base.OnValidate();
        if (ActionToBind == null) return;
        GetBindingInfo();
        UpdateBindingUI();
    }

    private void GetBindingInfo()
    {
        if (ActionToBind.action == null)
        {
            Debug.LogWarning("GetBindingInfo - Invalid Action Set");
            return;
        }

        ActionName = ActionToBind.action.name;

        if (ActionToBind.action.bindings.Count <= SelectedBinding)
        {
            Debug.LogWarning($"GetBindingInfo - Selected Binding Index out of range: TOTAL = { ActionToBind.action.bindings.Count } - INDEX = { SelectedBinding } " );
            return;
        }

        Binding = ActionToBind.action.bindings[SelectedBinding];
        BindingIndex = SelectedBinding;
    }

    private void UpdateBindingUI()
    {
        
    }
}
