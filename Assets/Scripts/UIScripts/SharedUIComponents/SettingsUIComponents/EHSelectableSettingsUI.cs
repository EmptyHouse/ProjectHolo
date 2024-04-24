using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public abstract class EHSelectableSettingsUI : EHSelectableUI
{
    [SerializeField]
    private TMP_Text TitleText;
    
    protected override void Start()
    {
        base.Start();
        InitializeSettingsValue();
    }

    public abstract void SaveValue();

    public abstract void InitializeSettingsValue();

    public override void SetDisabled(bool IsDisabled)
    {
        base.SetDisabled(IsDisabled);
        Color col = IsDisabled ? DisabledColor : Color.white;
        if (TitleText)
        {
            TitleText.color = col;
        }
    }
}
