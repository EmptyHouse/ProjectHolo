using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Formatters.Binary;
using UnityEngine;
using UnityEngine.Audio;

public enum ESettingType
{
    Int,
    Bool,
}

[Serializable]
public class EHSettingValue
{
    public string SettingId;
    public int IntValue;
}

[CreateAssetMenu(fileName = "GameUserSettings", menuName = "ScriptableObjects/GameUserSettings", order = 1)]
public class EHGameUserSettings : ScriptableObject
{
    private const string GameUserSettingsFileName = "GameUserSettings.dat";
    public const string FullScreenKey = "IsFullScreen";
    public const string MasterVolumeKey = "MasterVolume";

    private List<EHSettingValue> CurrentSettings;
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

                CurrentSettings = Formatter.Deserialize(Stream) as List<EHSettingValue>;
                Stream.Close();
                if (CurrentSettings.Count == 0)
                {
                    CurrentSettings = EHGameInstance.Instance.DataTableManager.GetGameUserSettingsTable()
                        .GetDefaultSettingsList();
                }
            }
            catch (Exception e)
            {
               CurrentSettings = EHGameInstance.Instance.DataTableManager.GetGameUserSettingsTable().GetDefaultSettingsList();
                Debug.LogError(e);
            }
        }
        else
        {
            CurrentSettings = EHGameInstance.Instance.DataTableManager.GetGameUserSettingsTable().GetDefaultSettingsList();
        }

        if (GetIntValue(MasterVolumeKey, out int MasterVolume))
        {
            SetMasterVolume(MasterVolume);
        }

        if (GetBoolValue(FullScreenKey, out bool IsFullScreen))
        {
            SetFullScreen(IsFullScreen);
        }
    }

    #region getter functions
    public bool GetIntValue(string Key, out int Value)
    {
        EHSettingValue SettingValue = GetSettingValueByKey(Key);
        if (SettingValue == null)
        {
            Value = 0;
            return false;
        }

        Value = SettingValue.IntValue;
        return true;
    }

    public bool GetBoolValue(string Key, out bool Value)
    {
        EHSettingValue SettingValue = GetSettingValueByKey(Key);
        if (SettingValue == null)
        {
            Value = false;
            return false;
        }

        Value = SettingValue.IntValue != 0;
        return true;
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

    public void SetIntValue(string Key, int Value)
    {
        EHSettingValue SettingValue = GetSettingValueByKey(Key);
        if (SettingValue == null)
        {
            Debug.LogWarning("Setting Value was not found for key: " + Key);
            return;
        }

        EHGameUserSettingRow SettingRow = EHGameInstance.Instance.DataTableManager.GetUserSettingByRow(Key);
        if (SettingRow != null)
        {
            Value = Mathf.Clamp(Value, SettingRow.MinIntValue, SettingRow.MaxIntValue);
        }
        SettingValue.IntValue = Value;
    }

    public void SetBoolValue(string Key, bool Value)
    {
        EHSettingValue SettingValue = GetSettingValueByKey(Key);
        if (SettingValue == null)
        {
            Debug.LogWarning("Setting Value was not found for key: " + Key);
            return;
        }

        SettingValue.IntValue = Value ? 1 : 0;
    }
    #endregion setter functions

    private EHSettingValue GetSettingValueByKey(string Key)
    {
        foreach (EHSettingValue SettingValue in CurrentSettings)
        {
            if (SettingValue.SettingId == Key)
                return SettingValue;
        }

        return null;
    }

    public void ResetToDefaults()
    {
        
    }

    public void SetMasterVolume(int Value)
    {
        SetIntValue(MasterVolumeKey, Value);
        GetIntValue(MasterVolumeKey, out int AudioVal);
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

    public void SetFullScreen(bool Value)
    {
        if (Application.platform == RuntimePlatform.WebGLPlayer)
        {
            return;
        }

        SetBoolValue(FullScreenKey, Value);
        if (GetBoolValue(FullScreenKey, out bool FullScreenOn))
        {
            GetResolution(FullScreenOn, out int ScreenWidth, out int ScreenHeight);
            Screen.SetResolution(ScreenWidth, ScreenHeight, FullScreenOn);
        }
    }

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
