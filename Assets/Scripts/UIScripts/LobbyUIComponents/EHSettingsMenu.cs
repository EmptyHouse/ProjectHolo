using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHSettingsMenu : EHBaseScene
{
    public override void OnBackButtonPressed(bool IsDown)
    {
        base.OnBackButtonPressed(IsDown);
        if (IsDown)
        {
            PopMe();
        }
    }
}
