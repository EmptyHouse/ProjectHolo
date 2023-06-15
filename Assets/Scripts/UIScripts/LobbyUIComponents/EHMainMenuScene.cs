using System.Collections;
using System.Collections.Generic;
using UnityEngine.UI;
using UnityEngine;

public class EHMainMenuScene : EHBaseScene
{
    [SerializeField, Tooltip("The icons that will appear in the main menu when specific option is selected.")]
    private Sprite[] SelectableIconList;
    
    [SerializeField]
    private Image OptionIcon;
    
    [SerializeField]
    private SceneField OnBackScene;
    
    #region button events

    protected override void SelectUIElement(int SelectableIndex, bool ForceSelect = false)
    {
        base.SelectUIElement(SelectableIndex, ForceSelect);
        if (SelectableIndex >= 0 && SelectableIndex < SelectableIconList.Length)
        {
            OptionIcon.sprite = SelectableIconList[SelectableIndex];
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

    public override void OnBackButtonPressed(bool IsDown)
    {
        base.OnBackButtonPressed(IsDown);
        
        if (IsDown)
        {
            EHGameInstance.Instance.LoadLevel(OnBackScene);
        }
    }
}
