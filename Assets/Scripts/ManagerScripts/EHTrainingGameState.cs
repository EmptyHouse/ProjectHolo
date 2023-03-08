using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

namespace EmptyHouse.Training
{
    public enum EOpponentBlock
    {
        None,
        BlockAll,
        BlockRandom,
    }

    public enum EOpponentStanceType
    {
        None,
        Crouching,
        Jumping,
        Count,
    }

    public class EHTrainingGameState : EHGameState
    {
        public UnityAction OnTrainingSettingsUpdated;
        
        // Training Settings
        public EOpponentBlock BlockType { get; private set; }
        public EOpponentStanceType StanceType { get; private set; }
        
        public override ushort TicksRemaining => UInt16.MaxValue;

        private void Update()
        {
            if (Gamepad.current.selectButton.wasPressedThisFrame)
            {
                int StanceValue = ((int) StanceType) + 1;
                StanceValue %= ((int) EOpponentStanceType.Count);
                UpdateOpponentStanceType((EOpponentStanceType)StanceValue);
            }
        }

        public override void InitializeGameState()
        {
            base.InitializeGameState();
            SetMatchState(EMatchState.InMatch);
            foreach (EHBaseController Controller in PlayerControllers)
            {
                Controller.PlayerState.OnComboCountUpdated += OnComboCountUpdated;
            }
        }

        private void OnComboCountUpdated(FComboData comboData)
        {
            if (comboData.ComboCount == 0)
            {
                foreach (EHBaseController Controller in PlayerControllers)
                {
                    Controller.PossessedCharacter.DamageComponent.ResetHealth();
                }
            }
        }

        public void UpdateOpponentStanceType(EOpponentStanceType StanceType)
        {
            if (this.StanceType == StanceType) return;
            this.StanceType = StanceType;
            OnTrainingSettingsUpdated?.Invoke();
        }
    }
}


