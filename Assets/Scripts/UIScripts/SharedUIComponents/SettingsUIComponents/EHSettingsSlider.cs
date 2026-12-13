using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.UI.HUD;
using TMPro;
using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.UI.Shared.Settings
{
    public class EHSettingsSlider : EHSelectableSettingsUI
    {
        private enum ESettingsValue
        {
            MasterVolume,
            MusicVolume,
            SoundFXVolume,
        }

        [SerializeField] 
        private ESettingsValue SettingType;
        [SerializeField] 
        private TMP_Text SliderValueText;
        [SerializeField] 
        private EHSlider Slider;
        [SerializeField]
        private int MinValue;

        [SerializeField] private int MaxValue;
        private int CachedValue;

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

        public override void InitializeSettingsValue()
        {
            CachedValue = GetSettingsValue();
            OnSliderValueChanged(CachedValue);
            Slider.SetValue(CachedValue);
        }
    
        private int GetSettingsValue()
        {
            EHGameUserSettings UserSettings = EHGameInstance.Instance.GetGameUserSettings();
            switch (SettingType)
            {
                case ESettingsValue.MasterVolume:
                    return UserSettings.GetMasterVolume();
                case ESettingsValue.MusicVolume:
                    return UserSettings.GetMusicVolume();
                case ESettingsValue.SoundFXVolume:
                    return UserSettings.GetSoundFXVolume();
            }
            return 0;
        }

        public override void SaveValue()
        {
            EHGameUserSettings UserSettings = EHGameInstance.Instance.GetGameUserSettings();
            switch (SettingType)
            {
                case ESettingsValue.MasterVolume:
                    UserSettings.SetMasterVolume(CachedValue);
                    return;
                case ESettingsValue.MusicVolume:
                    UserSettings.SetMusicVolume(CachedValue);
                    return;
                case ESettingsValue.SoundFXVolume:
                    UserSettings.SetSoundFXVolume(CachedValue);
                    return;
            }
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
            CachedValue = Value;
        }

        public override void SetDisabled(bool IsDisabled)
        {
            base.SetDisabled(IsDisabled);
            Color col = IsDisabled ? DisabledColor : Color.white;
            SliderValueText.color = col;
            Slider.SetSliderColor(col);
        }
    }
}