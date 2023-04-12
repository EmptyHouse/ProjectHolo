
using System;
using UnityEngine;
using UnityEngine.Events;

public class EHLanguageTable : MonoBehaviour
{
    public UnityAction OnCurrentLanguageUpdated;
    
    public enum ESupportedLanguages
    {
        English,
        Japanese,
        Count,
    }

    public ESupportedLanguages CurrentlySetLanguage;

    public void SetCurrentLanguage(ESupportedLanguages Language)
    {
        
    }

    public static string LanguageToString(ESupportedLanguages Language)
    {
        switch (Language)
        {
            case ESupportedLanguages.English: return "English";
            case ESupportedLanguages.Japanese: return "Japanese";
        }

        return "Not Supported";
    }
}

public class EHLanguageData : EHTableRow
{
    public Guid EntryId;
    public string Category;
    
    public string DefaultText;
    public string JapaneseText;
    public string SpanishText;
}
