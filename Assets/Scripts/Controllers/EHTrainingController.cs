using System;
using System.Collections;
using System.Collections.Generic;
using EmptyHouse.Training;
using UnityEngine;

// We may have to include something to swap between different types of controllers for our training mode in the future...
public class EHTrainingController : EHBaseController
{
    private EButtonInput ButtonInput;
    
    protected void Start()
    {
        OnTrainingSettingsSet();
        ((EHTrainingGameState)EHGameInstance.Instance.GameState).OnTrainingSettingsUpdated += OnTrainingSettingsSet;
    }
    
    public void OnTrainingSettingsSet()
    {
        EHTrainingGameState GameState = GetTrainingGameState();
        ButtonInput = EButtonInput.None;
        switch (GameState.StanceType)
        {
            case EOpponentStanceType.None:
                
                break;
            case EOpponentStanceType.Crouching:
                ButtonInput = EButtonInput.Down;
                break;
            case EOpponentStanceType.Jumping:
                ButtonInput = EButtonInput.Up;
                break;
        }
    }

    protected override EButtonInput GetCurrentInputState()
    {
        return ButtonInput;
    }

    private EHTrainingGameState GetTrainingGameState()
    {
        return (EHTrainingGameState)EHGameInstance.Instance.GameState;
    }
}
