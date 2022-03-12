using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHTrainingGameState : EHGameState
{
    public override ushort TicksRemaining => UInt16.MaxValue;

    public override void InitializeGameState()
    {
        base.InitializeGameState();
        SetGameState(EMatchState.InMatch);
    }
}
