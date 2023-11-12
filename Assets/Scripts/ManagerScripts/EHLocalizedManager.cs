using System.Collections;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Events;

public enum ELocalizedLanguage
{
    EN, // English 
    CN, // Chinese
    None,
}

public class EHLocalizedManager : MonoBehaviour
{
    private UnityAction OnUpdateLanguage;
    [SerializeField]
    private TextAsset[] LocalizedTextAssets;
    private Dictionary<int, string> LanguageLookupTable;
    [SerializeField]
    private ELocalizedLanguage CurrentLanguage = ELocalizedLanguage.None;

    public void LoadLanguage()
    {
        // if (CurrentLanguage == LanguageId) return;
        
        int Index = (int) CurrentLanguage;
        if (Index < 0 || Index >= LocalizedTextAssets.Length)
        {
            Debug.LogWarning("Invalid Localized Index " + Index);
            return;
        }
        Dictionary<string, string> DeserializedJson = JsonConvert.DeserializeObject<Dictionary<string, string>>(LocalizedTextAssets[Index].text);
        LanguageLookupTable = new Dictionary<int, string>();
        foreach (var LocalizedData in DeserializedJson)
        {
            int KeyHash = LocalizedData.Key.GetHashCode();
            if (LanguageLookupTable.ContainsKey(KeyHash))
            {
                Debug.LogError("Duplicate Key Found: " + LocalizedData.Key);
                continue;
            }
            LanguageLookupTable.Add(KeyHash, LocalizedData.Value);
        }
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
