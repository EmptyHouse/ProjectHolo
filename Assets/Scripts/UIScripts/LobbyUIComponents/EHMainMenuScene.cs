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
    }

    public void OnNetworkedGamePressed()
    {
        
    }

    public void OnSettingsPressed()
    {
        
    }

    public void OnExitGamePressed()
    {
        Application.Quit();
    }
    #endregion button events

    public override void OnBackButtonPressed()
    {
        EHGameInstance.Instance.LoadLevel(OnBackScene);
    }
}
