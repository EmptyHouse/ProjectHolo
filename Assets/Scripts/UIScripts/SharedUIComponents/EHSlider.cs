using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class EHSlider : MonoBehaviour
{
    public UnityEvent<int> OnValueChanged;
    
    [SerializeField]
    private int MinValue = 0;
    [SerializeField]
    private int MaxValue = 1000;
    [SerializeField]
    private Image FillImage;
    [SerializeField]
    private int Value;

    #region monobehaviour methods

    private void Start()
    {
        SetValue(Value);
    }

    private void OnValidate()
    {
        if (FillImage == null) return;
        if (!Application.isPlaying)
        {
            SetValue(Value);
        }
    }
    #endregion monobehaviour methods

    public void SetMaxValue(int MaxValue)
    {
        this.MaxValue = MaxValue;
        SetValue(Value);
    }

    public void SetMinValue(int MinValue)
    {
        this.MinValue = MinValue;
        SetValue(Value);
    }

    public void SetValue(int Value)
    {
        this.Value = Mathf.Clamp(Value, MinValue, MaxValue);
        float ImageFillValue = (float)this.Value / (MaxValue - MinValue);
        FillImage.fillAmount = ImageFillValue;
        OnValueChanged?.Invoke(Value);
    }

    public int GetValue() => Value;

    public void SetFillImage(Sprite FillImageSprite)
    {
        FillImage.sprite = FillImageSprite;
    }

    public void SetSliderColor(Color Col)
    {
        FillImage.color = Col;
    }
}
