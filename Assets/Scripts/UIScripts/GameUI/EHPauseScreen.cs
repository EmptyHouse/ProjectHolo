using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class EHPauseScreen : EHBaseScene
{
    [SerializeField]
    private Image Highlight;
    [SerializeField] 
    private SceneField MainMenuScene;

    [SerializeField] 
    private TMP_Text PlayerText;

    private int CachedPlayerNum;

    private bool CantUnpause = false;

    protected override void Awake()
    {
        base.Awake();
        gameObject.SetActive(false);
    }

    public override void OnShowScene()
    {
        base.OnShowScene();
        CantUnpause = true;
        StartCoroutine(WaitToUnpauseAfterOneGrame());
        List<InputDevice> Inputs = new List<InputDevice>();
        // if (EHGameInstance.Instance.Player1InputDevice != null) Inputs.Add(EHGameInstance.Instance.Player1InputDevice);
        // if (EHGameInstance.Instance.Player2InputDevice != null) Inputs.Add(EHGameInstance.Instance.Player2InputDevice);
        // AssociatedHUD.UIPlayerController.InitializePlayerInput(Inputs.ToArray());
        AssociatedHUD.PlayAudio(EHBaseHUD.EAudioType.Submit);
    }

    public void AssignPlayerControllerFromPlayerNum(int PlayerNum)
    {
        CachedPlayerNum = PlayerNum;
        InputDevice Device = EHGameInstance.Instance.GetPlayerInputDeviceByIndex(PlayerNum - 1);
        AssociatedHUD.UIPlayerController.InitializePlayerInput(new InputDevice[] {Device});
        PlayerText.text = $"P{PlayerNum}";
    }

    public override void OnBackButtonPressed(bool IsDown, int Index)
    {
        base.OnBackButtonPressed(IsDown, Index);
        OnResumePressed();
    }

    public override void OnConfirmButtonPressed(bool IsDown, int Index)
    {
        if (CantUnpause) return;
        base.OnConfirmButtonPressed(IsDown, Index);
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
        AssociatedHUD.PushScene("Settings");
    }

    public void OnQuitPressed()
    {
        EHGameInstance.Instance.LoadLevel(MainMenuScene);
    }

    private IEnumerator ResumeAfterOneFrame()
    {
        yield return null;
        EHLocalGameMode LocalGameMode = (EHLocalGameMode) EHGameInstance.Instance.GameMode;
        LocalGameMode.PauseGame(CachedPlayerNum);
    }

    private IEnumerator WaitToUnpauseAfterOneGrame()
    {
        yield return null;
        CantUnpause = false;
    }
}
