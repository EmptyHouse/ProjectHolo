using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public abstract class EHSelectableSettingsUI : EHSelectableUI
{
    [SerializeField]
    protected string SettingKey;
    
    protected virtual void Start()
    {
        UpdateSettingName();
        UpdateSettingsValue();
    }

    public abstract void UpdateSettingsValue();

    public abstract void UpdateSettingName();
}
