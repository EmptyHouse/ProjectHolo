using EmptyHouseGames.ProjectHolo.Managers;
using UnityEngine;
using UnityEngine.UI;

namespace EmptyHouseGames.ProjectHolo.UI.Shared.Settings
{
    public class EHSettingsToggle : EHSelectableSettingsUI
    {
        private enum ESettingsType
        {
            FullScreen,
            // Training Settings
            Training_ShowHitBoxes,
            Training_ShowUserInput,
            Training_ShowInputHistory,
            Training_ShowHitstun,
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

        protected override void Awake()
        {
            base.Awake();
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
                case ESettingsType.Training_ShowHitBoxes:
                    UserSettings.SetShowTrainingHitboxes(CachedValue);
                    return;
                case ESettingsType.Training_ShowInputHistory:
                    UserSettings.SetShowTrainingInputHistory(CachedValue);
                    return;
                case ESettingsType.Training_ShowUserInput:
                    UserSettings.SetShowTrainingUserInput(CachedValue);
                    return;
                case ESettingsType.Training_ShowHitstun:
                    UserSettings.SetShowTrainingHitstun(CachedValue);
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
                case ESettingsType.Training_ShowHitBoxes:
                    return UserSettings.GetShowTrainingHitboxes();
                case ESettingsType.Training_ShowHitstun:
                    return UserSettings.GetShowTrainingHitstun();
                case ESettingsType.Training_ShowInputHistory:
                    return UserSettings.GetShowTrainingInputHistory();
                case ESettingsType.Training_ShowUserInput:
                    return UserSettings.GetShowTrainingUserInput();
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
}