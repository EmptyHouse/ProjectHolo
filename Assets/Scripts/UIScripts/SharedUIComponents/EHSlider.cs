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
    private Slider UISlider;
    [SerializeField]
    private int Value;

    #region monobehaviour methods
    private void OnValidate()
    {
        if (UISlider == null) return;
        UISlider.wholeNumbers = true;
        UISlider.minValue = MinValue;
        UISlider.maxValue = MaxValue;
        SetValue(Value);
    }
    #endregion monobehaviour methods

    public void SetMaxValue(int MaxValue)
    {
        this.MaxValue = MaxValue;
        UISlider.maxValue = MaxValue;
    }

    public void SetMinValue(int MinValue)
    {
        this.MinValue = MinValue;
        UISlider.minValue = MinValue;
    }

    public void SetValue(int Value)
    {
        this.Value = Mathf.Clamp(Value, MinValue, MaxValue);
        UISlider.value = this.Value;
    }    
}
