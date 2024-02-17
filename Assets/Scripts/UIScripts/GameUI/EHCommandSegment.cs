using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class EHCommandSegment : MonoBehaviour
{
    [SerializeField] private TMP_Text CommandNameText;
    [SerializeField] private Image CommandIcon;
    [SerializeField] private Image CharacterSprite;

    public void SetCommandData(EHCharacterCommandData CommandData)
    {
        CommandNameText.text = CommandData.CommandName;
        CommandIcon.sprite = CommandData.CommandIcons;
        CharacterSprite.sprite = CommandData.CommandImage;
    }
}
