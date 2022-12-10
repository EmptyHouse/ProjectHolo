using System;

public class EHTrainingGameState : EHGameState
{
    public override ushort TicksRemaining => UInt16.MaxValue;

    public override void InitializeGameState()
    {
        base.InitializeGameState();
        SetMatchState(EMatchState.InMatch);
    }
}
