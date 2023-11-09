using TMPro;
using UnityEngine;

[RequireComponent(typeof(TMP_Text))]
public class EHLocalizedTextComponent : MonoBehaviour
{
    [SerializeField]
    private string TextId;
    private TMP_Text TextComponent;

    private void Start()
    {
        TextComponent = GetComponent<TMP_Text>();
        UpdateTextFromId();
    }

    public void SetTextId(string TextId)
    {
        this.TextId = TextId;
        UpdateTextFromId();
    }

    private void UpdateTextFromId()
    {
        EHLocalizedManager LocalizedManager = EHGameInstance.Instance.GetLocalizedManager();
        if (LocalizedManager == null)
        {
            Debug.LogWarning("No Valid Localize Manager was found");
            return;
        }

        TextComponent.text = LocalizedManager.GetTextById(TextId);
    }
}