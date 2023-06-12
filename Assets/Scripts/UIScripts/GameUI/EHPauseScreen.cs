using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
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

    public override void OnShowScene()
    {
        base.OnShowScene();
        List<InputDevice> Inputs = new List<InputDevice>();
        if (EHGameInstance.Instance.Player1InputDevice != null) Inputs.Add(EHGameInstance.Instance.Player1InputDevice);
        if (EHGameInstance.Instance.Player2InputDevice != null) Inputs.Add(EHGameInstance.Instance.Player2InputDevice);
        AssociatedHUD.UIPlayerController.InitializePlayerInput(Inputs.ToArray());
    }

    public override void OnBackButtonPressed(bool IsDown)
    {
        base.OnBackButtonPressed(IsDown);
        OnResumePressed();
    }

    public override void OnHideScene()
    {
        base.OnHideScene();
        AssociatedHUD.UIPlayerController.UninitializePlayerInput();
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
