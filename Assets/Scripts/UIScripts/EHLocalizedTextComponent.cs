using System;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(TMP_Text))]
public class EHLocalizedTextComponent : MonoBehaviour
{
    [SerializeField] 
    private FText DefaultText;
    public TMP_Text TextComponent { get; private set; }

    private void Awake()
    {
        TextComponent = GetComponent<TMP_Text>();
        SetText(DefaultText);
    }

    public void SetText(FText TextId)
    {
        if (!TextId.IsValid()) return;
        TextComponent.text = TextId.ToString();
    }

    public void SetTextWithParams(FText Text, params object[] args)
    {
        TextComponent.text = string.Format(Text.ToString(), args);
    }
}