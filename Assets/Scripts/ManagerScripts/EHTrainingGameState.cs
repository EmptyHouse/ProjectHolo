using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

namespace EmptyHouseGames.Training
{
    public enum EOpponentBlock
    {
        None,
        BlockAll,
        Count,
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
            if (Gamepad.current.leftShoulder.wasPressedThisFrame || Keyboard.current.digit1Key.wasPressedThisFrame)
            {
                int StanceValue = ((int) StanceType) + 1;
                StanceValue %= ((int) EOpponentStanceType.Count);
                UpdateOpponentStanceType((EOpponentStanceType)StanceValue);
            }

            if (Gamepad.current.rightShoulder.wasPressedThisFrame || Keyboard.current.digit2Key.wasPressedThisFrame)
            {
                int BlockValue = ((int) BlockType) + 1;
                BlockValue %= ((int) EOpponentBlock.Count);
                UpdateBlockingType((EOpponentBlock)BlockValue);
            }
        }

        public override void InitializeGameState()
        {
            base.InitializeGameState();
            SetMatchState(EMatchState.InMatch);
            foreach (EHBaseController Controller in PlayerControllers)
            {
                Controller.PlayerState.OnComboCountUpdated += OnComboCountUpdated;
                Controller.PlayerState.SetMeterToMax();
            }
        }

        private void OnComboCountUpdated(FComboData comboData)
        {
            if (comboData.ComboCount == 0)
            {
                foreach (EHBaseController Controller in PlayerControllers)
                {
                    Controller.PossessedCharacter.DamageComponent.ResetHealth();
                    Controller.PlayerState.SetBurstToMax();
                    Controller.PlayerState.SetMeterToMax();
                }
            }
        }

        public void UpdateOpponentStanceType(EOpponentStanceType StanceType)
        {
            if (this.StanceType == StanceType) return;
            this.StanceType = StanceType;
            OnTrainingSettingsUpdated?.Invoke();
        }

        public void UpdateBlockingType(EOpponentBlock BlockType)
        {
            if (this.BlockType == BlockType)
            {
                return;
            }
            EHDebugUI.Instance.PrintMessage("BlockType Set: " + BlockType.ToString(), 2f);
            this.BlockType = BlockType;
            OnTrainingSettingsUpdated?.Invoke();
        }
    }
}


