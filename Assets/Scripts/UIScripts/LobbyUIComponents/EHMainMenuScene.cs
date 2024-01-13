using TMPro;
using UnityEngine.UI;
using UnityEngine;

public class EHMainMenuScene : EHBaseScene
{
    [SerializeField]
    private FMainMenuOptionData[] SelectableOptionData;
    [SerializeField]
    private EHLocalizedTextComponent SelectionDescText;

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
            SelectionDescText.SetText(SelectableOptionData[CurrentSelectableIndex].OptionText);
        }
    }

    public void OnLocalGamePressed()
    {
        AssociatedHUD.PushScene("ControllerSelect");
        EHGameInstance.Instance.GameConfig.GameModeType = EGameModeType.Local;
    }

    public void OnTrainingGamePressed()
    {
        AssociatedHUD.PushScene("ControllerSelect");
        EHGameInstance.Instance.GameConfig.GameModeType = EGameModeType.Training;
    }
    public void OnNetworkedGamePressed()
    {
        AssociatedHUD.PushScene("Multiplayer");
        EHGameInstance.Instance.GameConfig.GameModeType = EGameModeType.Networked;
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
    private struct FMainMenuOptionData
    {
        public FText OptionText;
        public Sprite OptionImage;
    }
}
