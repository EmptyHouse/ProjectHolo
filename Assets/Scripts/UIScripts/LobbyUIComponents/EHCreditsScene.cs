using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHCreditsScene : EHBaseScene
{
    public override void OnBackButtonPressed(bool IsDown, int Index)
    {
        base.OnBackButtonPressed(IsDown, Index);
        PopMe();
    }

    public override void OnCreditsButtonPressed(bool isDown, int Index)
    {
        base.OnCreditsButtonPressed(isDown, Index);
        PopMe();
    }
}
