using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public enum ELocalizedLanguage
{
    EN, // English 
    CN, // Chinese
    None,
}

[Serializable]
public class LocalizedContainer
{
    public List<LocalizedValue> KeyValueList;
}

[Serializable]
public class LocalizedValue
{
    public string Key;
    public string Value;
}

public class EHLocalizedManager : MonoBehaviour
{
    public UnityAction OnLanguageUpdated;
    [SerializeField]
    private TextAsset[] LocalizedTextAssets;
    private Dictionary<int, string> LanguageLookupTable;
    [SerializeField]
    private ELocalizedLanguage CurrentLanguage = ELocalizedLanguage.EN;

    // private void Update()
    // {
    //     // Debug, Remove later
    //     if (Keyboard.current.periodKey.wasPressedThisFrame)
    //     {
    //         if (CurrentLanguage == ELocalizedLanguage.CN)
    //         {
    //             CurrentLanguage = ELocalizedLanguage.EN;
    //         }
    //         else
    //         {
    //             CurrentLanguage = ELocalizedLanguage.CN;
    //         }
    //         LoadLanguage();
    //     }
    // }

    public void LoadLanguage(ELocalizedLanguage Language)
    {
        CurrentLanguage = Language;
        int Index = (int)CurrentLanguage;
        if (Index < 0 || Index >= LocalizedTextAssets.Length)
        {
            Debug.LogWarning("Invalid Localized Index " + Index);
            return;
        }
        LocalizedContainer DeserializedJson = JsonUtility.FromJson<LocalizedContainer>(LocalizedTextAssets[Index].text);
        LanguageLookupTable = new Dictionary<int, string>();
        foreach (var LocalizedData in DeserializedJson.KeyValueList)
        {
            int KeyHash = LocalizedData.Key.GetHashCode();
            if (LanguageLookupTable.ContainsKey(KeyHash))
            {
                Debug.LogError("Duplicate Key Found: " + LocalizedData.Key);
                continue;
            }
            LanguageLookupTable.Add(KeyHash, LocalizedData.Value);
        }
        OnLanguageUpdated?.Invoke();
    }

    public string GetTextById(int TextId)
    {
        if (LanguageLookupTable.ContainsKey(TextId))
        {
            return LanguageLookupTable[TextId];
        }
        return "null";
    }
}
