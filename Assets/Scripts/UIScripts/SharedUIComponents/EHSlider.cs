using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class EHSlider : MonoBehaviour
{
    [SerializeField]
    private int MinValue = 0;
    [SerializeField]
    private int MaxValue = 1000;
    [SerializeField]
    private Image FillImage;
    [SerializeField]
    private int Value;

    #region monobehaviour methods
    private void OnValidate()
    {
        if (FillImage == null) return;
        SetValue(Value);
    }
    #endregion monobehaviour methods

    public void SetMaxValue(int MaxValue)
    {
        this.MaxValue = MaxValue;
    }

    public void SetMinValue(int MinValue)
    {
        this.MinValue = MinValue;
    }

    public void SetValue(int Value)
    {
        this.Value = Mathf.Clamp(Value, MinValue, MaxValue);
        float ImageFillValue = (float)this.Value / (MaxValue - MinValue);
        FillImage.fillAmount = ImageFillValue;
    }    
}
