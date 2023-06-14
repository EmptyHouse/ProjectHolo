using System.Collections;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo;
using UnityEngine;
using UnityEngine.UI;

public class EHSettingsMenu : EHBaseScene
{
    [SerializeField]
    private Image HighlightImage;

    protected override void Awake()
    {
        base.Awake();
        gameObject.SetActive(false);
    }

    public override void OnShowScene()
    {
        base.OnShowScene();
        foreach (EHSelectableUI SelectableUI in SelectableUIList)
        {
            ((EHSelectableSettingsUI)SelectableUI).UpdateSettingsValue();
            HighlightImage.rectTransform.localPosition =
                new FVector2(0, GetCurrentlySelectedUI().transform.localPosition.y);
        }
    }

    protected override void SelectUIElement(int SelectableIndex, bool ForceSelect = false)
    {
        base.SelectUIElement(SelectableIndex, ForceSelect);
        HighlightImage.rectTransform.localPosition =
            new FVector2(0, GetCurrentlySelectedUI().transform.localPosition.y);
    }

    public void OnFullScreenButtonPressed()
    {
        EHGameUserSettings GameUserSettings = EHGameInstance.Instance.GetGameUserSettings();
        if (GameUserSettings.GetBoolValue(EHGameUserSettings.FullScreenKey, out bool Value))
        {
            GameUserSettings.SetBoolValue(EHGameUserSettings.FullScreenKey, !Value);
        }
    }

    public void OnMasterVolumeChanged(int Value)
    {
        EHGameUserSettings GameUserSettings = EHGameInstance.Instance.GetGameUserSettings();
        GameUserSettings.SetMasterVolume(Value);
    }
    
    public override void OnBackButtonPressed(bool IsDown)
    {
        base.OnBackButtonPressed(IsDown);
        if (IsDown)
        {
            PopMe();
            AssociatedHUD.PlayAudio(EHBaseHUD.EAudioType.Cancel);
        }
    }
}
