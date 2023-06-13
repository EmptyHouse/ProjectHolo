using System.Collections;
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

    private bool CantUnpause = false;

    protected override void Awake()
    {
        base.Awake();
        gameObject.SetActive(false);
    }

    protected virtual void SelectUIElement(int SelectableIndex, bool ForceSelect = false)
    {
        base.SelectUIElement(SelectableIndex, ForceSelect);
        Highlight.rectTransform.position = GetCurrentlySelectedUI().transform.position;
        AssociatedHUD.PlayAudio(EHBaseHUD.EAudioType.Move);
    }

    public override void OnShowScene()
    {
        base.OnShowScene();
        CantUnpause = true;
        StartCoroutine(WaitToUnpauseAfterOneGrame());
        List<InputDevice> Inputs = new List<InputDevice>();
        if (EHGameInstance.Instance.Player1InputDevice != null) Inputs.Add(EHGameInstance.Instance.Player1InputDevice);
        if (EHGameInstance.Instance.Player2InputDevice != null) Inputs.Add(EHGameInstance.Instance.Player2InputDevice);
        AssociatedHUD.UIPlayerController.InitializePlayerInput(Inputs.ToArray());
        AssociatedHUD.PlayAudio(EHBaseHUD.EAudioType.Submit);
    }

    public override void OnBackButtonPressed(bool IsDown)
    {
        base.OnBackButtonPressed(IsDown);
        OnResumePressed();
    }

    public override void OnConfirmButtonPressed(bool IsDown)
    {
        if (CantUnpause) return;
        base.OnConfirmButtonPressed(IsDown);
        OnResumePressed();
    }

    public override void OnHideScene()
    {
        base.OnHideScene();
        
        AssociatedHUD.UIPlayerController.UninitializePlayerInput();
        AssociatedHUD.PlayAudio(EHBaseHUD.EAudioType.Cancel);
    }

    public void OnResumePressed()
    {
        StartCoroutine(ResumeAfterOneFrame());
    }

    public void OnSettingsPressed()
    {
        AssociatedHUD.PushScene(SettingsScene);
    }

    public void OnQuitPressed()
    {
        EHGameInstance.Instance.LoadLevel(MainMenuScene);
    }

    private IEnumerator ResumeAfterOneFrame()
    {
        yield return null;
        EHLocalGameMode LocalGameMode = (EHLocalGameMode) EHGameInstance.Instance.GameMode;
        LocalGameMode.PauseGame();
    }

    private IEnumerator WaitToUnpauseAfterOneGrame()
    {
        yield return null;
        CantUnpause = false;
    }
}
