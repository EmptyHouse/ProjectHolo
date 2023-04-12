using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class EHCharacterSelectHUD : EHBaseHUD
{
    [SerializeField]
    private Canvas CharacterInfoCanvas;
    
    protected override void Awake()
    {
        base.Awake();
        GetComponent<Canvas>().worldCamera = Camera.main;
        CharacterInfoCanvas.transform.SetParent(null);
        CharacterInfoCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler Scaler = CharacterInfoCanvas.GetComponent<CanvasScaler>();
        Scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        Scaler.referenceResolution = new Vector2(1920, 1080);
    }
}
