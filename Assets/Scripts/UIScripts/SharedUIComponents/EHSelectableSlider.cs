using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class EHSelectableSlider : EHSelectableUI
{
    public UnityAction<int> OnValueChangedDel;
    private bool IsSelected;
    [SerializeField]
    private EHSlider Slider;

    [SerializeField] 
    private int MinValue = 0;

    [SerializeField] 
    private int MaxValue = 100;
    
    #region monobehaviour methods

    protected void Awake()
    {
        Slider = GetComponentInChildren<EHSlider>();
        if (Slider == null)
        {
            Debug.LogWarning("No Associated Slider was found for " + name);
        }
    }
    #endregion monobehaviour methods

    private void InitializeSlider()
    {
        
    }

    #region override functions
    public override void OnSelected()
    {
        IsSelected = true;
    }

    public override void OnDeselected()
    {
        IsSelected = false;
    }

    public override void OnPressed()
    {
        
    }
    #endregion override functions
}
