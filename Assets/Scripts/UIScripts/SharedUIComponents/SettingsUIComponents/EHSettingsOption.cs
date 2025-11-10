using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.Library;
using EmptyHouseGames.ProjectHolo.Managers;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace EmptyHouseGames.ProjectHolo.UI.Shared.Settings
{
    public class EHSettingsOption : EHSelectableSettingsUI
    {
        public UnityAction OnSelectionChanged;
    
        private enum ESettingsType
        {
            Resolution,
            Language,
            ActiveDisplay,
        
            // Training Settings
            Training_BotStance,
            Training_BotBlockType,
            Training_BotAwakeType,
            Training_TimeScale,
        
            OnlineCharacter,
            OnlineColor,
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
        private FText[] Options;
        [SerializeField]
        private EHLocalizedTextComponent OptionText;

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

        public virtual FText[] GetAllAvailableOptions()
        {
            if (IsDisabled) return new FText[0];
            EHGameUserSettings UserSettings = EHGameInstance.Instance.GetGameUserSettings();
            switch (SettingType)
            {
                case ESettingsType.Resolution:
                    return UserSettings.GetAllResolutionStrings();
                case ESettingsType.Language:
                    return UserSettings.GetAllAvailableLanguages();
                case ESettingsType.ActiveDisplay:
                    return UserSettings.GetAllActiveDisplays();
                case ESettingsType.Training_BotStance:
                    return UserSettings.GetTrainingBotStanceOptions();
                case ESettingsType.Training_BotAwakeType:
                    return UserSettings.GetBotAwakeTypeOptions();
                case ESettingsType.Training_BotBlockType:
                    return UserSettings.GetTrainingBotBlockTypeOptions();
                case ESettingsType.Training_TimeScale:
                    return UserSettings.GetTrainingTimeScaleOptions();
                case ESettingsType.OnlineCharacter:
                    return UserSettings.GetOnlineCharacterOptions();
                case ESettingsType.OnlineColor:
                    return UserSettings.GetOnlineColorOptions();
            
            }
            return null;
        }

        public virtual int GetSelectedOption()
        {
            if (IsDisabled) return 0;
            EHGameUserSettings UserSettings = EHGameInstance.Instance.GetGameUserSettings();
            switch (SettingType)
            {
                case ESettingsType.Resolution:
                    string CurrentResolution = UserSettings.GetCurrentResolution();
                    for (int i = 0; i < Options.Length; ++i)
                    {
                        if (CurrentResolution == Options[i].ToString())
                        {
                            return i;
                        }
                    }
                    return 0;
                case ESettingsType.Language:
                    return (int)UserSettings.GetCurrentlySelectedLanguage();
                case ESettingsType.ActiveDisplay:
                    return UserSettings.GetActiveDisplay();
                case ESettingsType.Training_BotStance:
                    return (int) UserSettings.GetTrainingBotStance();
                case ESettingsType.Training_BotAwakeType:
                    return (int) UserSettings.GetBotAwakeType();
                case ESettingsType.Training_BotBlockType:
                    return (int) UserSettings.GetTrainingBotBlockType();
                case ESettingsType.Training_TimeScale:
                    return (int) UserSettings.GetTrainingTimeScale();
                case ESettingsType.OnlineCharacter:
                    return (int) UserSettings.GetOnlineCharacterId();
                case ESettingsType.OnlineColor:
                    return UserSettings.GetOnlineColorIndex();
            }
            return 0;
        }
    
        public override void SaveValue()
        {
            if (IsDisabled) return;
            EHGameUserSettings UserSettings = EHGameInstance.Instance.GetGameUserSettings();
            switch (SettingType)
            {
                case ESettingsType.Resolution:
                    if (Options.Length <= 0)
                    {
                        return;
                    }
                    UserSettings.SetResolutionByString(Options[CurrentIndex].ToString());
                    return;
                case ESettingsType.Language:
                    UserSettings.SetLanguage((ELocalizedLanguage)CurrentIndex);
                    return;
                case ESettingsType.ActiveDisplay:
                    UserSettings.SetActiveDisplay(CurrentIndex);
                    return;
                case ESettingsType.Training_BotStance:
                    UserSettings.SetTrainingBotStance((EOpponentStanceType)CurrentIndex);
                    return;
                case ESettingsType.Training_BotAwakeType:
                    UserSettings.SetBotAwakeType((EOpponentAwakeType)CurrentIndex);
                    return;
                case ESettingsType.Training_BotBlockType:
                    UserSettings.SetTrainingBotBlockType((EOpponentBlock)CurrentIndex);
                    return;
                case ESettingsType.Training_TimeScale:
                    UserSettings.SetTrainingTimeScale((ETrainingTimeScale) CurrentIndex);
                    return;
                case ESettingsType.OnlineCharacter:
                    UserSettings.SetOnlineCharacterId((ECharacterType)CurrentIndex);
                    return;
                case ESettingsType.OnlineColor:
                    UserSettings.SetOnlineCharacterColor(CurrentIndex);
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
            if (IsDisabled) return;
        
            if (Options.Length == 0) return;
            OptionText.SetText(Options[CurrentIndex]);
            OnSelectionChanged?.Invoke();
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
            OptionText.SetTextColor(col);
            RightArrow.color = col;
            LeftArrow.color = col;
            Frame.color = col;
        }

        public int GetCurrentIndex() => CurrentIndex;
    }
}