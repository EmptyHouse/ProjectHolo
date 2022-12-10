using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class EHControllerPlayerPanel : MonoBehaviour
{
    [SerializeField]
    private Image BackgroundPanel;
    [SerializeField]
    private TMP_Text CPUText;
    [SerializeField]
    private RectTransform ControllerPosition;

    public void SetIsOccupied(bool IsOccupied)
    {
        BackgroundPanel.color = IsOccupied ? Color.white : new Color(.5f, .5f, .5f);
        CPUText.gameObject.SetActive(!IsOccupied);
    }

    public Vector2 GetControllerPosition() => ControllerPosition.anchoredPosition;
}