using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;


public class EHSettingsToggle : EHSelectableSettingsUI
{
    private enum ESettingsType
    {
        FullScreen,
    }

    [SerializeField] 
    private ESettingsType SettingType;
    [SerializeField]
    private EHButton Button;
    [SerializeField]
    private Image ToggleImage;
    [SerializeField]
    private Sprite SpriteOptionOn;
    [SerializeField]
    private Sprite SpriteOptionOff;
    
    public bool CachedValue { get; private set; }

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

    public override void InitializeSettingsValue()
    {
        CachedValue = GetSettingsValue();
        UpdateValue();
    }

    public override void SaveValue()
    {
        EHGameUserSettings UserSettings = EHGameInstance.Instance.GetGameUserSettings();
        switch (SettingType)
        {
            case ESettingsType.FullScreen:
                UserSettings.SetFullScreen(CachedValue);
                return;
        }
    }
    #endregion

    private void UpdateValue()
    {
        ToggleImage.sprite = CachedValue ? SpriteOptionOn : SpriteOptionOff;
    }

    private bool GetSettingsValue()
    {
        EHGameUserSettings UserSettings = EHGameInstance.Instance.GetGameUserSettings();
        switch (SettingType)
        {
            case ESettingsType.FullScreen:
                return UserSettings.GetFullScreen();
        }

        return false;
    }

    private void OnButtonPressed()
    {
        CachedValue = !CachedValue;
        UpdateValue();
    }

    public override void SetDisabled(bool IsDisabled)
    {
        base.SetDisabled(IsDisabled);
        Color col = IsDisabled ? DisabledColor : Color.white;
        ToggleImage.color = col;
    }
}
