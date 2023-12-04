using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHTrainingPlayerInputUI : MonoBehaviour
{
    [SerializeField] private EHTrainingJoystickUI JoystickUI;
    [SerializeField] private EHTrainingButton LightAttackButton;
    [SerializeField] private EHTrainingButton MediumAttackButton;
    [SerializeField] private EHTrainingButton HeavyAttackButton;
    [SerializeField] private EHTrainingButton SpecialAttackButton;

    private EHBaseController CachedPlayerOneController;

    private void Start()
    {
        InitializeController();
    }

    private void InitializeController()
    {
        int Index = EHGameInstance.Instance.Player1InputDevice == null ? 1 : 0;
        CachedPlayerOneController = EHGameInstance.Instance.GameState.GetPlayerControllerByIndex(Index);
        CachedPlayerOneController.OnButtonPressedEvent += OnPlayerInputUpdated;
        CachedPlayerOneController.OnButtonReleasedEvent += OnPlayerInputUpdated;
    }
    
    private void OnPlayerInputUpdated(EHPlayerController.EButtonInput ButtonInput)
    {
        ButtonInput = CachedPlayerOneController.CurrentInput;
        JoystickUI.SetJoystickPosition(ButtonInput);
        
        LightAttackButton.UpdateButtonOn((ButtonInput & EHBaseController.EButtonInput.Light) != 0);
        MediumAttackButton.UpdateButtonOn((ButtonInput & EHBaseController.EButtonInput.Medium) != 0);
        HeavyAttackButton.UpdateButtonOn((ButtonInput & EHBaseController.EButtonInput.Heavy) != 0);
        SpecialAttackButton.UpdateButtonOn((ButtonInput & EHBaseController.EButtonInput.Special) != 0);
        
    }
}
