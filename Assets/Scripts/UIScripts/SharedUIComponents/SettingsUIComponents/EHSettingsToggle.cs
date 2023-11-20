using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;


public class EHSettingsToggle : EHSelectableSettingsUI
{
    
    [SerializeField]
    private EHButton Button;
    [SerializeField]
    private Image ToggleImage;
    [SerializeField]
    private Sprite SpriteOptionOn;
    [SerializeField]
    private Sprite SpriteOptionOff;
    
    public bool Value { get; private set; }

    private void Awake()
    {
        Button.OnButtonPressedEvent.AddListener(OnButtonPressed);
    }

    protected override void OnValidate()
    {
        base.OnValidate();
    }

    #region override functions
    public override void OnSelected()
    {
        Button.OnSelected();
    }

    public override void OnDeselected()
    {
        Button.OnDeselected();
    }

    public override void OnPressed()
    {
        Button.OnPressed();
    }

    public override void UpdateSettingsValue()
    {
        EHGameUserSettings GameUserSettings = EHGameInstance.Instance.GetGameUserSettings();
        // if (GameUserSettings.GetBoolValue(SettingKey, out bool Value))
        // {
        //     if (ToggleImage)
        //     {
        //         ToggleImage.sprite = Value ? SpriteOptionOn : SpriteOptionOff;
        //     }
        // }
    }

    public override void UpdateSettingName()
    {
        EHGameUserSettings GameUserSettings = EHGameInstance.Instance.GetGameUserSettings();
        // if (GameUserSettings.GetSettingName(SettingKey, out string Name))
        // {
        //     //Button.SetButtonText(Name);
        // }
        // else
        // {
        //     Debug.LogWarning("Setting Id Was Not Found: " + SettingKey);
        // }
    }

    #endregion

    private void OnButtonPressed()
    {
        UpdateSettingsValue();
    }
}
