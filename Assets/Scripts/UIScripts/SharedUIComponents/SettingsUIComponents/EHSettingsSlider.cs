using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class EHSettingsSlider : EHSelectableSettingsUI
{
    [SerializeField]
    private TMP_Text SliderText;

    [SerializeField] 
    private TMP_Text SliderValueText;

    [SerializeField] 
    private EHSlider Slider;

    protected override void Start()
    {
        base.Start();
        EHGameUserSettingRow UserSettingsRow = EHGameInstance.Instance.DataTableManager.GetUserSettingByRow(SettingKey);
        if (UserSettingsRow == null)
        {
            Debug.LogWarning("Could not find data table row..." + SettingKey);
            return;
        }

        Slider.SetMinValue(UserSettingsRow.MinIntValue);
        Slider.SetMaxValue(UserSettingsRow.MaxIntValue);
        Slider.OnValueChanged.AddListener(OnSliderValueChanged);
    }


    #region override fucntions
    public override void OnSelected()
    {
        
    }

    public override void OnDeselected()
    {
    }

    public override void OnPressed()
    {
    }

    public override void UpdateSettingsValue()
    {
        EHGameUserSettings GameUserSettings = EHGameInstance.Instance.GetGameUserSettings();
        if (GameUserSettings.GetIntValue(SettingKey, out int Value))
        {
            Slider.SetValue(Value);
            SliderValueText.text = Value.ToString();
            
        }
    }

    public override void UpdateSettingName()
    {
        EHGameUserSettingsTable UserSettingsTable = EHGameInstance.Instance.DataTableManager.GetGameUserSettingsTable();
        EHGameUserSettingRow SettingsRow = UserSettingsTable.FindRow(SettingKey);
        if (SettingsRow == null)
        {
            Debug.LogWarning("Setting Not Found: " + SettingKey);
            return;
        }

        SliderText.text = SettingsRow.SettingName;
    }

    public override void OnHorizontalDirectionChanged(int XInput)
    {
        base.OnHorizontalDirectionChanged(XInput);
        if (XInput == 0) return;
        int PreviousValue = Slider.GetValue();
        Slider.SetValue(Slider.GetValue() + XInput);
        if (PreviousValue != Slider.GetValue())
        {
            EHGameInstance.Instance.GameHUD.PlayAudio(EHBaseHUD.EAudioType.Scroll);
        }
    }

    #endregion override functions

    private void OnSliderValueChanged(int Value)
    {
        SliderValueText.text = Slider.GetValue().ToString();
    }
}
