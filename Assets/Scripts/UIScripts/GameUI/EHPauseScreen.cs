using UnityEngine;
using UnityEngine.UI;

public class EHPauseScreen : EHBaseScene
{
    [SerializeField]
    private Image Highlight;
    [SerializeField]
    private EHBaseScene SettingsScene;
    [SerializeField] 
    private SceneField MainMenuScene;

    protected virtual void SelectUIElement(int SelectableIndex, bool ForceSelect = false)
    {
        base.SelectUIElement(SelectableIndex, ForceSelect);
        Highlight.rectTransform.position = GetCurrentlySelectedUI().transform.position;
    }
    
    public void OnResumePressed()
    {
        EHLocalGameMode LocalGameMode = (EHLocalGameMode) EHGameInstance.Instance.GameMode;
        LocalGameMode.PauseGame();
    }

    public void OnSettingsPressed()
    {
        AssociatedHUD.PushScene(SettingsScene);
    }

    public void OnQuitPressed()
    {
        EHGameInstance.Instance.LoadLevel(MainMenuScene);
    }
}
