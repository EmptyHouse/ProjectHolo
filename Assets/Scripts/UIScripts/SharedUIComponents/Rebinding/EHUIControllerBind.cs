using UnityEngine;
using UnityEngine.InputSystem;

namespace EmptyHouseGames.ProjectHolo.UI.Shared
{
    public class EHUIControllerBind : EHButton
    {
        [SerializeField] 
        private InputActionReference ActionToBind;
        [SerializeField]
        private int SelectedBinding;
        [Header("Binding Info")] 
        [SerializeField]
        private InputBinding Binding;
        [SerializeField]
        private EHUIInputKey UIInputKeyIcon;
        private InputAction AssociatedAction = null;
    
        public void SetUpInputAction(HoloGameInput Input)
        {
            AssociatedAction = Input.FindAction(ActionToBind.action.name, true);
            UpdateBindingUI();
        }
    
        protected override void OnValidate()
        {
            base.OnValidate();
            if (ActionToBind == null) return;
            GetBindingInfo(ActionToBind);
        }
    
        private void GetBindingInfo(InputAction Action)
        {
            if (Action == null)
            {
                Debug.LogWarning("GetBindingInfo - Invalid Action Set");
                return;
            }
    
            if (Action.bindings.Count <= SelectedBinding)
            {
                Debug.LogWarning($"GetBindingInfo - Selected Binding Index out of range: TOTAL = { Action.bindings.Count } - INDEX = { SelectedBinding } " );
                return;
            }
    
            Binding = Action.bindings[SelectedBinding];
        }
    
        public void UpdateBindingUI()
        {
            GetBindingInfo(AssociatedAction);
            UIInputKeyIcon?.SetAction(AssociatedAction);
        }
    
        public InputAction GetInputAction()
        {
            return AssociatedAction ?? ActionToBind.action;
        }
    
        public int GetBindingIndex() => SelectedBinding;
    }
}