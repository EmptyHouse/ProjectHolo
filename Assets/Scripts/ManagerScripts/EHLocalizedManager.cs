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
    private Dictionary<string, string> LanguageLookupTable;
    private ELocalizedLanguage CurrentLanguage = ELocalizedLanguage.None;

    public void LoadLanguage(ELocalizedLanguage LanguageId)
    {
        if (CurrentLanguage == LanguageId) return;
        
        Debug.Log($"Loading Language ID: { LanguageId }");
        CurrentLanguage = LanguageId;
        int Index = (int) LanguageId;
        if (Index < 0 || Index >= LocalizedTextAssets.Length)
        {
            Debug.LogWarning("Invalid Localized Index " + Index);
            return;
        }
        LanguageLookupTable = JsonConvert.DeserializeObject<Dictionary<string, string>>(LocalizedTextAssets[Index].text);
    }

    public string GetTextById(string TextId)
    {
        if (LanguageLookupTable.ContainsKey(TextId))
        {
            return LanguageLookupTable[TextId];
        }

        return "null";
    }
}
