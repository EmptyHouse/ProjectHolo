using System;

public class EHTrainingGameState : EHGameState
{
    public override ushort TicksRemaining => UInt16.MaxValue;

    public override void InitializeGameState()
    {
        base.InitializeGameState();
        SetMatchState(EMatchState.Intro);
        foreach (EHBaseController Controller in PlayerControllers)
        {
            Controller.PlayerState.OnComboCountUpdated += OnComboCountUpdated;
        }
    }

    private void OnComboCountUpdated(FComboData comboData)
    {
        if (comboData.ComboCount == 0)
        foreach (EHBaseController Controller in PlayerControllers)
        {
            Controller.PossessedCharacter.DamageComponent.ResetHealth();
        }
    }
}
