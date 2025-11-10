using EmptyHouseGames.ProjectHolo.UI.HUD;
using EmptyHouseGames.ProjectHolo.UI.Shared.Settings;
using UnityEngine;
using UnityEngine.UI;

namespace EmptyHouseGames.ProjectHolo.UI.Lobby
{
    public class EHSettingsMenu : EHBaseScene
    {
        [SerializeField]
        private Image HighlightImage;
        [SerializeField] 
        private EHSelectableSettingsUI[] SelectableUIToDisable;
    
        public override void OnShowScene()
        {
            base.OnShowScene();
            foreach (EHSelectableUI SelectableUI in SelectableUIList)
            {
                ((EHSelectableSettingsUI)SelectableUI).InitializeSettingsValue();
                HighlightImage.rectTransform.localPosition =
                    new FVector2(0, GetCurrentlySelectedUI().transform.localPosition.y);
            }
    
            if (Application.platform == RuntimePlatform.WindowsEditor)
            {
                foreach (EHSelectableSettingsUI Setting in SelectableUIToDisable)
                {
                    Setting.SetDisabled(true);
                }
            }
        }
    
        protected override void SelectUIElement(int SelectableIndex, bool ForceSelect = false)
        {
            base.SelectUIElement(SelectableIndex, ForceSelect);
            HighlightImage.rectTransform.localPosition =
                new FVector2(0, GetCurrentlySelectedUI().transform.localPosition.y);
        }
    
        public override void OnSubmitButtonPressed(bool IsDown, int Index)
        {
            base.OnSubmitButtonPressed(IsDown, Index);
            SaveOnAcceptButtonPressed();
        }
    
        public virtual void SaveOnAcceptButtonPressed()
        {
            foreach (EHSelectableUI SelectableUI in SelectableUIList)
            {
                ((EHSelectableSettingsUI)SelectableUI).SaveValue();
            }
        }
    
        public override void OnBackButtonPressed(bool IsDown, int Index)
        {
            base.OnBackButtonPressed(IsDown, Index);
            if (IsDown)
            {
                PopMe();
                AssociatedHUD.PlayAudio(EHBaseHUD.EAudioType.Cancel);
            }
        }
    }
}

