using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine.UI;
using UnityEngine;

public class EHMainMenuScene : EHBaseScene
{
    [SerializeField]
    private EHMainMenuOptionData[] SelectableOptionData;
    [SerializeField]
    private TMP_Text SelectionDescText;

    [SerializeField]
    private Image OptionIcon;
    
    [SerializeField]
    private SceneField OnBackScene;

    #region button events

    protected override void SelectUIElement(int SelectableIndex, bool ForceSelect = false)
    {
        base.SelectUIElement(SelectableIndex, ForceSelect);
        if (CurrentSelectableIndex >= 0 && CurrentSelectableIndex < SelectableOptionData.Length)
        {
            OptionIcon.sprite = SelectableOptionData[CurrentSelectableIndex].OptionImage;
            SelectionDescText.text = SelectableOptionData[CurrentSelectableIndex].OptionDescription;
        }
    }

    public void OnLocalGamePressed()
    {
        AssociatedHUD.PushScene("ControllerSelect");
        EHGameInstance.Instance.GameConfig.GameModeType = "local";
    }

    public void OnTrainingGamePressed()
    {
        AssociatedHUD.PushScene("ControllerSelect");
        EHGameInstance.Instance.GameConfig.GameModeType = "training";
    }
    public void OnNetworkedGamePressed()
    {
        AssociatedHUD.PushScene("Multiplayer");
        EHGameInstance.Instance.GameConfig.GameModeType = "networked";
    }

    public void OnSettingsPressed()
    {
        AssociatedHUD.PushScene("Settings");
    }

    public void OnExitGamePressed()
    {
        Application.Quit();
    }
    #endregion button events

    public override void OnBackButtonPressed(bool IsDown, int Index)
    {
        base.OnBackButtonPressed(IsDown, Index);
        
        if (IsDown)
        {
            EHGameInstance.Instance.LoadLevel(OnBackScene);
        }
    }
    
    [System.Serializable]
    private struct EHMainMenuOptionData
    {
        public string OptionDescription;
        public Sprite OptionImage;
    }
}
