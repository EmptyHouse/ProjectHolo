using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHUIBorder : MonoBehaviour
{
    [SerializeField] private RectTransform BorderTransform;

    private void Start()
    {
        StartCoroutine(WaitOneFrameToResize());
    }


    private IEnumerator WaitOneFrameToResize()
    {
        float Scale = 16f / 9f;
        float ScreenRatio = (float)Screen.width / Screen.height;

        if (BorderTransform)
        {
            Rect Rect = BorderTransform.rect;
            if (ScreenRatio > Scale)
            {
                float ScaledWidth = Rect.width * ScreenRatio / Scale;
                BorderTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, ScaledWidth);
            }
            else
            {
                BorderTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Rect.height * Scale / ScreenRatio);
            }
        }
        yield return null;
        this.gameObject.SetActive(false);
        this.gameObject.SetActive(true);
    }
    
    
}
