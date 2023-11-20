using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Formatters.Binary;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.InputSystem;

public enum ESettingType
{
    Int,
    Bool,
}

[Serializable]
public class EHSettingsSave
{
    public bool IsFullScreen { get; set; }
    public int MasterVolume { get; set; }
    public Dictionary<string, string> Player1GamepadBindings { get; set; }
    public Dictionary<string, string> Player2GamepadBindings { get; set; }
}

[CreateAssetMenu(fileName = "GameUserSettings", menuName = "ScriptableObjects/GameUserSettings", order = 1)]
public class EHGameUserSettings : ScriptableObject
{
    private const string GameUserSettingsFileName = "GameUserSettings.dat";
    public const string FullScreenKey = "IsFullScreen";
    public const string MasterVolumeKey = "MasterVolume";

    private EHSettingsSave CurrentSettings;
    [SerializeField]
    private AudioMixer SoundMixer;
    
    // Audio values
    private const float MutedVolume = -80;

    public void SaveGameSettings()
    {
        try
        {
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
        InitializeGameUserSettings();
    }

    #region getter functions

    private EHSettingsSave GetDefaultSettingsSave()
    {
        return new EHSettingsSave()
        {
            IsFullScreen = true,
            MasterVolume = 10,
            Player1GamepadBindings = new Dictionary<string, string>(),
            Player2GamepadBindings = new Dictionary<string, string>()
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

    public void SetPlayerGamepadInputBindings(Dictionary<string, string> ReboundInputs, int PlayerIndex)
    {
        if (PlayerIndex == 0)
            CurrentSettings.Player1GamepadBindings = ReboundInputs;
        else
            CurrentSettings.Player2GamepadBindings = ReboundInputs;
    }
    
    public Dictionary<string, string> GetPlayerGamepadInputBindings(int PlayerIndex)
    {
        var PlayerAltInput = PlayerIndex == 0 ? CurrentSettings.Player1GamepadBindings : CurrentSettings.Player2GamepadBindings;
        if (PlayerAltInput == null)
        {
            PlayerAltInput = new Dictionary<string, string>();
        }

        return PlayerAltInput;
    }

    public void ResetToDefaults()
    {
        CurrentSettings = GetDefaultSettingsSave();
        InitializeGameUserSettings();
    }

    private void InitializeGameUserSettings()
    {
        SetMasterVolume(CurrentSettings.MasterVolume);
        SetFullScreen(CurrentSettings.IsFullScreen);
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
            float Volume = Mathf.Log10(((float)AudioVal) / 10f) * 40f;
            SoundMixer.SetFloat(MasterVolumeKey, Volume);
        }
    }

    public int GetMasterVolume() => CurrentSettings.MasterVolume;

    public void SetFullScreen(bool Value)
    {
        if (Application.platform == RuntimePlatform.WebGLPlayer)
        {
            return;
        }

        CurrentSettings.IsFullScreen = Value;
        GetResolution(Value, out int ScreenWidth, out int ScreenHeight);
        Screen.SetResolution(ScreenWidth, ScreenHeight, Value);
    }

    public bool GetFullScreen() => CurrentSettings.IsFullScreen;
    #endregion

    public void GetResolution(bool IsFullScreen, out int Width, out int Height)
    {
#if UNITY_WEBGL
        if (IsFullScreen)
        {
            Width = Display.main.systemWidth;
            Height = Display.main.systemHeight;
            return;
        }
        Width = 1920 / 2;
        Height = 1080 / 2;
#else
        if (IsFullScreen)
        {
            Width = Display.main.systemWidth;
            Height = Display.main.systemHeight;
            return;
        }
        Width = 1280;
        Height = 720;
#endif
    }
    // NOTE: Move this to a data table. The only thing we should need to save is the int value and the id...
}
