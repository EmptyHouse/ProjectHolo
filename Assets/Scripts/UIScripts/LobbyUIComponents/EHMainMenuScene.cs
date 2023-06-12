using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHMainMenuScene : EHBaseScene
{
    [SerializeField]
    private SceneField OnBackScene;
    
    #region button events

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
