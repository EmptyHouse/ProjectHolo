using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Events;
using UnityEngine.InputSystem;

using System.Runtime.Serialization.Formatters.Binary;
using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.DataTables;
using EmptyHouseGames.ProjectHolo.Library;
using EmptyHouseGames.ProjectHolo.Managers;

namespace EmptyHouseGames.ProjectHolo
{
    public enum ESettingType
    {
        Int,
        Bool,
    }

    [Serializable]
    public struct FKeybindData
    {
        public string ActionName;
        public int BindingIndex;
        public string KeybindPath;
    }

    [Serializable]
    public struct FOnlineData
    {
        public ECharacterType CharacterId;
        public int CharacterColor;
        public int GamesPlayed;
        public int GamesWon;
        public string PlayerName;
    }

    [Serializable]
    public struct FPlayData
    {
        public string CharacterId;
        public int GamesPlayed;
        public int GamesWon;
    }

    [Serializable]
    public struct FGamePlayData
    {
        public int LocalGamesPlayed;
        public List<FPlayData> GamesPlayed;
    }

    [Serializable]
    public class EHSettingsSave
    {
        public const int SettingsVersion = 7;

        public bool IsFullScreen { get; set; }
        public int MasterVolume { get; set; } // Added Version 3
        public int SoundFXVolume { get; set; } // Added Version 3
        public int Display { get; set; } // Added Version 6
        public int MusicVolume { get; set; }
        public string Resolution { get; set; }
        public ELocalizedLanguage Language { get; set; }
        public List<FKeybindData> Player1GamepadBindings { get; set; }// Added Version 6
        public List<FKeybindData> Player2GamepadBindings { get; set; }// Added Version 6
        public List<FKeybindData> OnlineGamepadBindings { get; set; }// Added Version 7
        public List<FKeybindData> Player1KeyboardBindings { get; set; }// Added Version 6
        public List<FKeybindData> Player2KeyboardBindings { get; set; }// Added Version 6
        public List<FKeybindData> OnlineKeyboardBindings { get; set; }// Added Version 7
        public EHTrainingSettingsSave TrainingSettingsSave { get; set; }
        public FOnlineData OnlineData { get; set; }
        public int SavedSettingsVersion { get; set; }

        public void ValidateSavedGameUserSettings()
        {
            if (SavedSettingsVersion < 3)
            {
                MusicVolume = 10;
                SoundFXVolume = 10;
            }

            if (SavedSettingsVersion < 6)
            {
                Player1GamepadBindings = new List<FKeybindData>();
                Player2GamepadBindings = new List<FKeybindData>();
                Player1KeyboardBindings = new List<FKeybindData>();
                Player2KeyboardBindings = new List<FKeybindData>();
            }

            if (SavedSettingsVersion < 7)
            {
                OnlineGamepadBindings = new List<FKeybindData>();
                OnlineKeyboardBindings = new List<FKeybindData>();
            }
        }
    }

    [Serializable]
    public class EHTrialSaveFile
    {
        public List<string> CompletedCombos;
    }

    [Serializable]
    public class EHTrainingSettingsSave
    {
        public bool Training_ShowHitboxes { get; set; } = false;
        public bool Training_ShowUserInput { get; set; } = true;
        public bool Training_ShowInputHistory { get; set; } = true;
        public bool Training_ShowHitstun { get; set; } = false;
        public ETrainingTimeScale Training_TimeScale { get; set; } = 0;
        public EOpponentStanceType Training_BotStance { get; set; } = 0;
        public EOpponentBlock Training_BotBlock { get; set; } = 0;
        public EOpponentAwakeType Training_BotAwake { get; set; } = 0;
    }

    [CreateAssetMenu(fileName = "GameUserSettings", menuName = "ScriptableObjects/GameUserSettings", order = 1)]
    public class EHGameUserSettings : ScriptableObject
    {
        #region events
        public UnityAction OnTrainingOptionsChanged;
        #endregion
    
        private const string GameUserSettingsFileName = "GameUserSettings.dat";
        public const string FullScreenKey = "IsFullScreen";
        private const string MasterVolumeKey = "MasterVolume";
        private const string MusicVolumeKey = "MusicVolume";
        private const string SoundFxKey = "SoundFxVolume";

        private EHSettingsSave CurrentSettings;
        [SerializeField]
        private AudioMixer SoundMixer;
    
        // Audio values
        private const float MutedVolume = -80;

        public void SaveGameSettings()
        {
            try
            {
                CurrentSettings.SavedSettingsVersion = EHSettingsSave.SettingsVersion;
                BinaryFormatter formatter = new BinaryFormatter();
                string path = Path.Join(Application.persistentDataPath, GameUserSettingsFileName);
                FileStream stream = new FileStream(path, FileMode.Create);
                formatter.Serialize(stream, CurrentSettings);
                stream.Close();
            }
            catch (Exception e)
            {
                Debug.LogError(e);
            }
            OnTrainingOptionsChanged?.Invoke();
        }

        public void LoadGameSettings()
        {
            string path = Path.Join(Application.persistentDataPath, GameUserSettingsFileName);

            if (File.Exists(path))
            {
                try
                {
                    BinaryFormatter Formatter = new BinaryFormatter();
                    FileStream Stream = new FileStream(path, FileMode.Open);

                    CurrentSettings = Formatter.Deserialize(Stream) as EHSettingsSave;
                    Stream.Close();
                    if (CurrentSettings == null)
                    {
                        CurrentSettings = GetDefaultSettingsSave();
                    }
                }
                catch (Exception e)
                {
                    CurrentSettings = GetDefaultSettingsSave();
                    Debug.LogError(e);
                }
            }
            else
            {
                CurrentSettings = GetDefaultSettingsSave();
            }

            if (CurrentSettings.TrainingSettingsSave == null)
            {
                CurrentSettings.TrainingSettingsSave = new EHTrainingSettingsSave();
            }
            CurrentSettings.ValidateSavedGameUserSettings();
            InitializeGameUserSettings();
        }

        #region getter functions

        private EHSettingsSave GetDefaultSettingsSave()
        {
            return new EHSettingsSave()
            {
                IsFullScreen = true,
                MasterVolume = 10,
                MusicVolume = 10,
                SoundFXVolume = 10,
                Player1GamepadBindings = new List<FKeybindData>(),
                Player2GamepadBindings = new List<FKeybindData>(),
                Player1KeyboardBindings = new List<FKeybindData>(),
                Player2KeyboardBindings = new List<FKeybindData>(),
                OnlineGamepadBindings = new List<FKeybindData>(),
                OnlineKeyboardBindings = new List<FKeybindData>(),
            };
        }

        public bool GetSettingName(string Key, out string Name)
        {
            EHGameUserSettingsTable UserSettingsTable = EHGameInstance.Instance.DataTableManager.GetGameUserSettingsTable();
            EHGameUserSettingRow UserSettingRow = UserSettingsTable.FindRow(Key);
            if (UserSettingRow == null)
            {
                Name = null;
                return false;
            }
            Name = UserSettingRow.SettingName;
            return true;
        }
        #endregion
    
        #region setter functions
        public void SetPlayerGamepadInputBindings(List<FKeybindData> ReboundInputs, int PlayerIndex)
        {
            bool isKeyboard = EHGameInstance.Instance.GetPlayerInputDeviceByIndex(PlayerIndex) is Keyboard;
            if (PlayerIndex < 0)
            {
                if (isKeyboard)
                    CurrentSettings.OnlineKeyboardBindings = ReboundInputs;
                else
                    CurrentSettings.OnlineGamepadBindings = ReboundInputs;
            }
            else if (PlayerIndex == 0)
            {
                if (isKeyboard)                
                    CurrentSettings.Player1KeyboardBindings = ReboundInputs;
                else                
                    CurrentSettings.Player1GamepadBindings = ReboundInputs;

            }
            else
            {
                if (isKeyboard)
                    CurrentSettings.Player2KeyboardBindings = ReboundInputs;
                else
                    CurrentSettings.Player2GamepadBindings = ReboundInputs;
            }
        }
    
        public List<FKeybindData> GetPlayerGamepadInputBindings(int PlayerIndex)
        {
            bool isKeyboard = EHGameInstance.Instance.GetPlayerInputDeviceByIndex(PlayerIndex) is Keyboard;

            List<FKeybindData> PlayerAltInput;
            if (PlayerIndex < 0)
            {
                PlayerAltInput =
                    isKeyboard ? CurrentSettings.OnlineKeyboardBindings : CurrentSettings.OnlineGamepadBindings;
            }
            else if (PlayerIndex == 0)
            {
                PlayerAltInput =
                    isKeyboard ? CurrentSettings.Player1KeyboardBindings : CurrentSettings.Player1GamepadBindings;
            }
            else
            {
                PlayerAltInput =
                    isKeyboard ? CurrentSettings.Player2KeyboardBindings : CurrentSettings.Player2GamepadBindings;
            }
            return PlayerAltInput ??= new List<FKeybindData>();
        }

        public void ResetToDefaults()
        {
            CurrentSettings = GetDefaultSettingsSave();
            InitializeGameUserSettings();
        }

        public void InitializeGameUserSettings()
        {
            SetMasterVolume(CurrentSettings.MasterVolume);
            SetMusicVolume(CurrentSettings.MusicVolume);
            SetSoundFXVolume(CurrentSettings.SoundFXVolume);
        
            SetFullScreen(CurrentSettings.IsFullScreen);
            SetActiveDisplay(CurrentSettings.Display);
            SetResolutionByString(CurrentSettings.Resolution);
            SetLanguage(CurrentSettings.Language);
        }

        public void SetMasterVolume(int Value)
        {
            Value = Mathf.Clamp(Value, 0, 10);
            CurrentSettings.MasterVolume = Value;
            int AudioVal = CurrentSettings.MasterVolume;
            if (AudioVal == 0)
            {
                SoundMixer.SetFloat(MasterVolumeKey, MutedVolume);
            }
            else
            {
                float Volume = SettingsVolumeToSoundMixerVolume(AudioVal);
                SoundMixer.SetFloat(MasterVolumeKey, Volume);
            }
        }

        public int GetMasterVolume() => CurrentSettings.MasterVolume;

        public void SetMusicVolume(int Value)
        {
            Value = Mathf.Clamp(Value, 0, 10);
            CurrentSettings.MusicVolume = Value;
            int AudioVal = CurrentSettings.MusicVolume;
            if (AudioVal == 0)
            {
                SoundMixer.SetFloat(MusicVolumeKey, MutedVolume);
            }
            else
            {
                float Volume = SettingsVolumeToSoundMixerVolume(AudioVal);
                SoundMixer.SetFloat(MusicVolumeKey, Volume);
            }
        }

        public int GetMusicVolume() => CurrentSettings.MusicVolume;

        public void SetSoundFXVolume(int Value)
        {
            Value = Mathf.Clamp(Value, 0, 10);
            CurrentSettings.SoundFXVolume = Value;
            int AudioVal = CurrentSettings.SoundFXVolume;
            if (AudioVal == 0)
            {
                SoundMixer.SetFloat(SoundFxKey, MutedVolume);
            }
            else
            {
                float Volume = SettingsVolumeToSoundMixerVolume(AudioVal);
                SoundMixer.SetFloat(SoundFxKey, Volume);
            }
        }

        public int GetActiveDisplay() => CurrentSettings.Display;

        public void SetActiveDisplay(int ActiveDisplay)
        {
            if (Application.platform == RuntimePlatform.Android || Application.platform == RuntimePlatform.WebGLPlayer) return;
        
            if (!CurrentSettings.IsFullScreen) return;
            if (ActiveDisplay >= Display.displays.Length || ActiveDisplay < 0)
            {
                ActiveDisplay = 0;
            }

            CurrentSettings.Display = ActiveDisplay;
            List<DisplayInfo> outDisplayInfo = new List<DisplayInfo>();
            Screen.GetDisplayLayout(outDisplayInfo);
            Screen.MoveMainWindowTo(outDisplayInfo[ActiveDisplay], Vector2Int.zero);
        }

        public int GetSoundFXVolume() => CurrentSettings.SoundFXVolume;
    
        private float SettingsVolumeToSoundMixerVolume(int SettingsVolume)
        {
            return Mathf.Log10(((float)SettingsVolume) / 10f) * 40f;
        }
    
        public void SetFullScreen(bool Value)
        {
            if (Application.platform == RuntimePlatform.WebGLPlayer)
            {
                return;
            }

            CurrentSettings.IsFullScreen = Value;
            Screen.SetResolution(Screen.currentResolution.width, Screen.currentResolution.height, Value);
        }

        public bool GetFullScreen() => CurrentSettings.IsFullScreen;
        #endregion

        public void SetResolutionByString(string ResolutionString)
        {
            if (string.IsNullOrEmpty(ResolutionString))
            {
                // Debug.LogWarning("Invalid Resolution String");
                return;
            }

            string[] ResolutionValues = ResolutionString.Split('x');
            if (ResolutionValues.Length < 2)
            {
                Debug.LogError("Not Enough Parameters in resolution string");
                return;
            }
            if (!int.TryParse(ResolutionValues[0], out int Width))
            {
                Debug.LogError("Invalid Width Value Parsed");
                return;
            }
            if (!int.TryParse(ResolutionValues[1], out int Height))
            {
                Debug.LogError("Invalid Height Value Parsed");
                return;
            }

            Screen.SetResolution(Width, Height, GetFullScreen());
        }

        public FText[] GetAllActiveDisplays()
        {
            List<DisplayInfo> outDisplayInfo = new List<DisplayInfo>();
            Screen.GetDisplayLayout(outDisplayInfo);
            FText[] AllDisplays = new FText[outDisplayInfo.Count];
            for (int i = 0; i < outDisplayInfo.Count; ++i)
            {
                AllDisplays[i] = outDisplayInfo[i].name;
            }
            return AllDisplays;
        }

        public FText[] GetAllResolutionStrings()
        {
            Resolution[] AllResolutions = GetAllAvailableResolutions();
            FText[] AllResolutions_String = new FText[AllResolutions.Length];
            for (int i = 0; i < AllResolutions.Length; ++i)
            {
                Resolution resolution = AllResolutions[i];
                AllResolutions_String[i] = $"{resolution.width}x{resolution.height}";
            }

            return AllResolutions_String;
        }

        public string GetCurrentResolution()
        {
            if (string.IsNullOrEmpty(CurrentSettings.Resolution))
            {
                return $"{Screen.currentResolution.width}x{Screen.currentResolution.height}";
            }

            return CurrentSettings.Resolution;
        }

        public Resolution[] GetAllAvailableResolutions()
        {
            List<Resolution> ResolutionList = new List<Resolution>();
            float sixteenbynineRes = 16f / 9f;
        
            foreach (Resolution resolution in Screen.resolutions)
            {
                float resRatio = (float)resolution.width / resolution.height;
                // Only Add Resolutions that are 16/9
                if (Mathf.Abs(sixteenbynineRes - resRatio) < .001f)
                {
                    ResolutionList.Add(resolution);
                }
            }

            return ResolutionList.ToArray();
        }
    
        public FText[] GetAllAvailableLanguages()
        {
            return new FText[]
            {
                "English",
                "简体中文",
                "繁體中文",
                "日本語",
                // "Indonesia",
                // "Español"
            };
        }

        public ELocalizedLanguage GetCurrentlySelectedLanguage()
        {
            if (CurrentSettings.Language < 0)
            {
                return 0;
            }

            if ((int)CurrentSettings.Language >= GetAllAvailableLanguages().Length)
            {
                return 0;
            }
        
            return CurrentSettings.Language;
        }

        public void SetLanguage(ELocalizedLanguage Language)
        {
            CurrentSettings.Language = Language;
            EHLocalizedManager LocalizedManager = EHGameInstance.Instance.GetLocalizedManager();
            LocalizedManager.LoadLanguage(CurrentSettings.Language);
        }
        // NOTE: Move this to a data table. The only thing we should need to save is the int value and the id...
        // Training Settings
        public bool GetShowTrainingHitboxes()
        {
            return CurrentSettings.TrainingSettingsSave.Training_ShowHitboxes;
        }

        public bool GetShowTrainingHitstun()
        {
            return CurrentSettings.TrainingSettingsSave.Training_ShowHitstun;
        }

        public void SetShowTrainingHitboxes(bool ShowHitboxes)
        {
            CurrentSettings.TrainingSettingsSave.Training_ShowHitboxes = ShowHitboxes;
        }

        public bool GetShowTrainingUserInput()
        {
            return CurrentSettings.TrainingSettingsSave.Training_ShowUserInput;
        }

        public void SetShowTrainingUserInput(bool ShowUserInput)
        {
            CurrentSettings.TrainingSettingsSave.Training_ShowUserInput = ShowUserInput;
        }

        public void SetShowTrainingHitstun(bool ShowHitstun)
        {
            CurrentSettings.TrainingSettingsSave.Training_ShowHitstun = ShowHitstun;
        }

        public bool GetShowTrainingInputHistory()
        {
            return CurrentSettings.TrainingSettingsSave.Training_ShowInputHistory;
        }

        public void SetShowTrainingInputHistory(bool ShowInputHistory)
        {
            CurrentSettings.TrainingSettingsSave.Training_ShowInputHistory = ShowInputHistory;
        }

        public EOpponentStanceType GetTrainingBotStance()
        {
            return CurrentSettings.TrainingSettingsSave.Training_BotStance;
        }

        public FText[] GetTrainingBotStanceOptions()
        {
            return new FText[]
            {
                "Trn_Stnd",
                "Trn_Crch",
                "Trn_Jmp",
            };
        }

        public void SetTrainingBotStance(EOpponentStanceType OpponentStanceType)
        {
            CurrentSettings.TrainingSettingsSave.Training_BotStance = OpponentStanceType;
        }

        public EOpponentBlock GetTrainingBotBlockType()
        {
            return CurrentSettings.TrainingSettingsSave.Training_BotBlock;
        }

        public FText[] GetTrainingBotBlockTypeOptions()
        {
            return new FText[]
            {
                "Trn_Nne",
                "Trn_BlckAll",
                "Trn_BlckFrst",
                "Trn_BlckAftrHit"
            };
        }

        public void SetTrainingBotBlockType(EOpponentBlock BotBlock)
        {
            CurrentSettings.TrainingSettingsSave.Training_BotBlock = BotBlock;
        }

        public EOpponentAwakeType GetBotAwakeType()
        {
            return CurrentSettings.TrainingSettingsSave.Training_BotAwake;
        }

        public FText[] GetBotAwakeTypeOptions()
        {
            return new FText[]
            {
                "Trn_Nne",
                "Trn_Atk",
                "Trn_Grab",
                "Key_Brst",
                "Trn_BkDsh",
                "Trn_Supa"
            };
        }

        public void SetBotAwakeType(EOpponentAwakeType AwakeType)
        {
            CurrentSettings.TrainingSettingsSave.Training_BotAwake = AwakeType;
        }

        public ETrainingTimeScale GetTrainingTimeScale()
        {
            return CurrentSettings.TrainingSettingsSave.Training_TimeScale;
        }

        public FText[] GetTrainingTimeScaleOptions()
        {
            return new FText[]
            {
                "1X",
                "1/2X",
                "1/4X"
            };
        }

        public void SetTrainingTimeScale(ETrainingTimeScale TimeScale)
        {
            CurrentSettings.TrainingSettingsSave.Training_TimeScale = TimeScale;
        }
    
        public FText[] GetOnlineCharacterOptions()
        {
            return new FText[]
            {
                "Char_ShrtGura",
                "Char_ShrtIna",
                "Char_ShrtKiara"
            };
        }

        public ECharacterType GetOnlineCharacterId()
        {
            return CurrentSettings.OnlineData.CharacterId;
        }
    
        public void SetOnlineCharacterId(ECharacterType CharacterSelect)
        {
            FOnlineData onlineData = CurrentSettings.OnlineData;
            onlineData.CharacterId = CharacterSelect;
            CurrentSettings.OnlineData = onlineData;
        }

        public FText[] GetOnlineColorOptions()
        {
            EHCharacterData CharacterData =
                EHGameInstance.Instance.DataTableManager.GetCharacterDataByCharacterType(CurrentSettings.OnlineData
                    .CharacterId);
            FText[] CharacterColors = new FText[CharacterData.ColorPalettes.Count];
        
            for (int i = 0; i < CharacterColors.Length; ++i)
            {
                CharacterColors[i] = i.ToString("00");
            }

            return CharacterColors;
        }

        public int GetOnlineColorIndex()
        {
            return CurrentSettings.OnlineData.CharacterColor;
        }

        public void SetOnlineCharacterColor(int ColorIndex)
        {
            FOnlineData OnlineData = CurrentSettings.OnlineData;
            OnlineData.CharacterColor = ColorIndex;
            CurrentSettings.OnlineData = OnlineData;
        }

        public void IncrementOnlineGamesPlayed(bool DidWin)
        {
            FOnlineData OnlineData = CurrentSettings.OnlineData;
            OnlineData.GamesPlayed++;
            OnlineData.GamesWon = DidWin ? OnlineData.GamesWon : OnlineData.GamesWon + 1;
            CurrentSettings.OnlineData = OnlineData;
            SaveGameSettings();
        }
    
        public FOnlineData GetOnlineData()
        {
            return CurrentSettings.OnlineData;
        }
    }
}