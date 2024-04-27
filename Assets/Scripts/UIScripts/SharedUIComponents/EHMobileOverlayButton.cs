using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.UIElements;
using Image = UnityEngine.UI.Image;


public class EHMobileOverlayButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    [SerializeField] private Sprite ButtonUpImage;
    [SerializeField] private Sprite ButtonDownImage;
    private Image ButtonSprite;

    private void Awake()
    {
        ButtonSprite = GetComponent<Image>();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        ButtonSprite.sprite = ButtonDownImage;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        ButtonSprite.sprite = ButtonUpImage;
    }
}
