using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class EHSettingsOption : EHSelectableSettingsUI
{
    private enum ESettingsType
    {
        Resolution,
        Language,
    }

    [SerializeField] 
    private ESettingsType SettingType;
    [SerializeField] 
    private Image OptionNotchPrefab;
    [SerializeField] 
    private Sprite OptionNotchSelected;
    [SerializeField] 
    private Sprite OptionNotchDeselected;
    private Image[] OptionNotches;
    private string[] Options;
    [SerializeField]
    private TMP_Text OptionText;

    [SerializeField] private Image RightArrow;
    [SerializeField] private Image LeftArrow;
    [SerializeField] private Image Frame;
    private int CurrentIndex;

    public override void OnSelected()
    {
        
    }

    public override void OnDeselected()
    {
        
    }

    public override void OnPressed()
    {
        
    }

    public string[] GetAllAvailableOptions()
    {
        EHGameUserSettings UserSettings = EHGameInstance.Instance.GetGameUserSettings();
        switch (SettingType)
        {
            case ESettingsType.Resolution:
                return UserSettings.GetAllResolutionStrings();
            case ESettingsType.Language:
                return UserSettings.GetAllAvailableLanguages();
        }
        return null;
    }

    public int GetSelectedOption()
    {
        EHGameUserSettings UserSettings = EHGameInstance.Instance.GetGameUserSettings();
        switch (SettingType)
        {
            case ESettingsType.Resolution:
                string CurrentResolution = UserSettings.GetCurrentResolution();
                for (int i = 0; i < Options.Length; ++i)
                {
                    if (CurrentResolution == Options[i])
                    {
                        return i;
                    }
                }
                return 0;
            case ESettingsType.Language:
                return (int)UserSettings.GetCurrentlySelectedLanguage();
        }
        return 0;
    }
    
    public override void SaveValue()
    {
        EHGameUserSettings UserSettings = EHGameInstance.Instance.GetGameUserSettings();
        switch (SettingType)
        {
            case ESettingsType.Resolution:
                if (Options.Length <= 0)
                {
                    return;
                }
                UserSettings.SetResolutionByString(Options[CurrentIndex]);
                return;
            case ESettingsType.Language:
                UserSettings.SetLanguage((ELocalizedLanguage)CurrentIndex);
                return;
        }
    }

    public override void OnHorizontalDirectionChanged(int XInput)
    {
        base.OnHorizontalDirectionChanged(XInput);
        if (Options.Length == 0 || XInput == 0) return;
        CurrentIndex = EHMath.Mod(CurrentIndex + XInput, Options.Length);
        UpdateValue();
    }

    private void UpdateValue()
    {
        if (Options.Length == 0) return;
        OptionText.text = Options[CurrentIndex];
    }

    public override void InitializeSettingsValue()
    {
        Options = GetAllAvailableOptions();
        CurrentIndex = GetSelectedOption();
        UpdateValue();
    }

    public override void SetDisabled(bool IsDisabled)
    {
        base.SetDisabled(IsDisabled);
        Color col = IsDisabled ? DisabledColor : Color.white;
        OptionText.color = col;
        RightArrow.color = col;
        LeftArrow.color = col;
        Frame.color = col;
    }
}
