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
    [SerializeField]
    private int MinValue;

    [SerializeField] private int MaxValue;

    protected override void Start()
    {
        base.Start();

        Slider.SetMinValue(MinValue);
        Slider.SetMaxValue(MaxValue);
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
        // if (GameUserSettings.GetIntValue(SettingKey, out int Value))
        // {
        //     Slider.SetValue(Value);
        //     SliderValueText.text = Value.ToString();
        // }
    }

    public override void UpdateSettingName()
    {
        EHGameUserSettingsTable UserSettingsTable = EHGameInstance.Instance.DataTableManager.GetGameUserSettingsTable();
        // EHGameUserSettingRow SettingsRow = UserSettingsTable.FindRow(SettingKey);
        // if (SettingsRow == null)
        // {
        //     Debug.LogWarning("Setting Not Found: " + SettingKey);
        //     return;
        // }
        //
        // SliderText.text = SettingsRow.SettingName;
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
