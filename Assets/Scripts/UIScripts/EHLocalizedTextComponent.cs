using System;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(TMP_Text))]
public class EHLocalizedTextComponent : MonoBehaviour
{
    [SerializeField] 
    private FText DefaultText;
    private object[] args;
    public TMP_Text TextComponent { get; private set; }

    private void Awake()
    {
        TextComponent = GetComponent<TMP_Text>();
        SetText(DefaultText);
        EHGameInstance.Instance.GetLocalizedManager().OnLanguageUpdated += OnLanguageUpdatedEvent;
    }

    private void OnDestroy()
    {
        if (!EHGameInstance.Instance) return;
        
        EHGameInstance.Instance.GetLocalizedManager().OnLanguageUpdated -= OnLanguageUpdatedEvent;
    }

    public void SetText(FText TextId)
    {
        if (!TextId.IsValid()) return;
        DefaultText = TextId;
        if (TextComponent)
        {
            TextComponent.text = TextId.ToString();
        }
    }
    
    public void SetTextColor(Color Col)
    {
        if (TextComponent)
        {
            TextComponent.color = Col;
        }
    }

    public FText GetText() => DefaultText;

    public void SetTextWithParams(FText Text, params object[] args)
    {
        this.args = args;
        TextComponent.text = string.Format(Text.ToString(), args);
    }

    private void OnLanguageUpdatedEvent()
    {
        if (args == null)
        {
            SetText(DefaultText);
            return;
        }
        SetTextWithParams(DefaultText, args);
    }
}