using TMPro;
using UnityEngine;

public class EHCharacterColorSelect : MonoBehaviour
{
    [SerializeField]
    private TMP_Text ColorSelectionText;

    public void UpdateColorSelection(int ColorSelectionIndex)
    {
        ColorSelectionIndex += 1;
        ColorSelectionText.text = ColorSelectionIndex.ToString("00");
    }
}
