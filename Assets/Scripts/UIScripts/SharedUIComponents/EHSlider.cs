using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;
using UnityEngine.UI;

/// <summary>
/// A fill bar. In a match it is only a view: the HUD sets it from the game state, so it is not saved for rollback.
/// </summary>
public class EHSlider : MonoBehaviour
{
    public UnityEvent<int> OnValueChanged;
    
    [SerializeField] private int MinValue = 0;
    [SerializeField] private int MaxValue = 1000;
    [SerializeField] private Image FillImage;
    [FormerlySerializedAs("Value")] [SerializeField] private int value;
    private int CurrentValue;

    #region monobehaviour methods

    private void Awake()
    {
        CurrentValue = value;
    }

    private void Start()
    {
        SetValue(CurrentValue);
    }

    private void OnValidate()
    {
        if (FillImage == null) return;
        if (!Application.isPlaying)
        {
            SetValue(value);
        }
    }
    #endregion monobehaviour methods

    public void SetMaxValue(int MaxValue)
    {
        this.MaxValue = MaxValue;
        SetValue(CurrentValue);
    }

    public void SetMinValue(int MinValue)
    {
        this.MinValue = MinValue;
        SetValue(CurrentValue);
    }

    public void SetValue(int Value)
    {
        CurrentValue = Mathf.Clamp(Value, MinValue, MaxValue);
        float ImageFillValue = (float)CurrentValue / (MaxValue - MinValue);
        FillImage.fillAmount = ImageFillValue;
        OnValueChanged?.Invoke(Value);
    }

    /// <summary>
    /// Sets the value only if it is different, so a view refreshed every frame doesn't fire OnValueChanged every frame
    /// </summary>
    public void SetValueIfChanged(int Value)
    {
        if (Mathf.Clamp(Value, MinValue, MaxValue) != CurrentValue) SetValue(Value);
    }

    public int GetValue() => CurrentValue;

    public void SetFillImage(Sprite FillImageSprite)
    {
        FillImage.sprite = FillImageSprite;
    }

    public void SetSliderColor(Color Col)
    {
        FillImage.color = Col;
    }
}
