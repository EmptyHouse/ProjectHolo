using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;
using UnityEngine.UI;

class SliderStateHolder : EHStateHolder
{
    public int Value;
}

public class EHSlider : MonoBehaviour, ISerializable, IRollbackTestIgnored
{
    /// <summary>
    /// Rollback id, set by EHGameSerializationManager when this is registered (its index in the registration list).
    /// Saved state refers to this object by this id. -1 while not registered.
    /// </summary>
    public int SimId { get; set; } = -1;

    public UnityEvent<int> OnValueChanged;
    
    [SerializeField] private int MinValue = 0;
    [SerializeField] private int MaxValue = 1000;
    [SerializeField] private Image FillImage;
    [FormerlySerializedAs("Value")] [SerializeField] private int value;
    private SliderStateHolder sliderStateHolder = new SliderStateHolder();
    
    private int r_Value
    {
        get => sliderStateHolder.Value;
        set => sliderStateHolder.Value = value;
    }

    #region monobehaviour methods

    private void Awake()
    {
        r_Value = value;
    }

    private void Start()
    {
        SetValue(r_Value);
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
        SetValue(r_Value);
    }

    public void SetMinValue(int MinValue)
    {
        this.MinValue = MinValue;
        SetValue(r_Value);
    }

    public void SetValue(int Value)
    {
        r_Value = Mathf.Clamp(Value, MinValue, MaxValue);
        float ImageFillValue = (float)r_Value / (MaxValue - MinValue);
        FillImage.fillAmount = ImageFillValue;
        OnValueChanged?.Invoke(Value);
    }

    public int GetValue() => r_Value;

    public void SetFillImage(Sprite FillImageSprite)
    {
        FillImage.sprite = FillImageSprite;
    }

    public void SetSliderColor(Color Col)
    {
        FillImage.color = Col;
    }

    public EHStateHolder SaveStateHolder()
    {
        return sliderStateHolder;
    }

    public void LoadStateHolder(EHStateHolder ReloadState)
    {
        sliderStateHolder = ReloadState as SliderStateHolder;
        SetValue(sliderStateHolder.Value);
    }
}
