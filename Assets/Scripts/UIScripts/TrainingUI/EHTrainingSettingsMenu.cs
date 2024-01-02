using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHTrainingSettingsMenu : EHSettingsMenu
{
    

    public override void OnBackButtonPressed(bool IsDown, int Index)
    {
        base.OnBackButtonPressed(IsDown, Index);
        foreach (EHSelectableUI SelectableUI in SelectableUIList)
        {
            ((EHSelectableSettingsUI)SelectableUI).SaveValue();
        }

        EHGameUserSettings Settings = EHGameInstance.Instance.GetGameUserSettings();
        Settings.OnTrainingOptionsChanged?.Invoke();
    }

    public override void SaveOnAcceptButtonPressed()
    {
        // Don't Save on Accept
    }
}
