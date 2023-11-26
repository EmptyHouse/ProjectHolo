using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public abstract class EHSelectableSettingsUI : EHSelectableUI
{
    protected readonly Color DisabledColor = new Color(.25f, .25f, .25f, .5f);
    [SerializeField]
    private TMP_Text TitleText;
    
    protected virtual void Start()
    {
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
