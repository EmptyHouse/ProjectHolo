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
        BlockFirst,
        BlockAfterFirst,
        BlockLow,
        BlockHigh,
        Count,
    }

    public enum EOpponentStanceType
    {
        Standing,
        Crouching,
        Jumping,
        Count,
    }

    public enum EOpponentAwakeType
    {
        None,
        Attack,
        Grab,
        Burst,
        BackStep,
        Super,
    }

    public class EHTrainingGameState : EHGameState
    {
        public UnityAction OnTrainingSettingsUpdated;
        
        // Training Settings
        public EOpponentBlock BlockType { get; private set; }
        public EOpponentStanceType StanceType { get; private set; }
        public EOpponentAwakeType OpponentAwakeType { get; private set; }
        
        public override int TicksRemaining => UInt16.MaxValue;
        private EHTrainingController CachedTrainingController;

        public override void InitializeGameState()
        {
            base.InitializeGameState();
            SetMatchState(EMatchState.InMatch);
            foreach (EHBaseController Controller in PlayerControllers)
            {
                Controller.PlayerState.OnComboCountUpdated += OnComboCountUpdated;
                Controller.PlayerState.SetMeterToMax();
            }

            EHGameUserSettings Settings = EHGameInstance.Instance.GetGameUserSettings();
            Settings.OnTrainingOptionsChanged += OnTrainingUserSettingsUpdated;
            BlockType = Settings.GetTrainingBotBlockType();
            OnTrainingUserSettingsUpdated();
        }

        public void OnDestroy()
        {
            if (EHGameInstance.Instance)
            {
                EHGameUserSettings Settings = EHGameInstance.Instance.GetGameUserSettings();
                Settings.OnTrainingOptionsChanged -= OnTrainingUserSettingsUpdated;
            }
        }

        private void OnComboCountUpdated(FComboData comboData)
        {
            if (comboData.ComboCount == 0)
            {
                foreach (EHBaseController Controller in PlayerControllers)
                {
                    Controller.PossessedCharacter.CharacterDamageComponent.ResetHealthTraining();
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
            this.BlockType = BlockType;
            OnTrainingSettingsUpdated?.Invoke();
        }

        public void UpdateBotAwakeType(EOpponentAwakeType OpponentAwakeType)
        {
            if (this.OpponentAwakeType == OpponentAwakeType)
            {
                return;
            }
            this.OpponentAwakeType = OpponentAwakeType;
            OnTrainingSettingsUpdated?.Invoke();
        }

        public void OnTrainingUserSettingsUpdated()
        {
            EHGameUserSettings Settings = EHGameInstance.Instance.GetGameUserSettings();
            UpdateOpponentStanceType(Settings.GetTrainingBotStance());
            UpdateBlockingType(Settings.GetTrainingBotBlockType());
            UpdateBotAwakeType(Settings.GetBotAwakeType());
        }

        public override void AddPlayerController(EHBaseController PlayerController)
        {
            base.AddPlayerController(PlayerController);
            if (PlayerController is EHTrainingController TrainingController)
            {
                CachedTrainingController = TrainingController;
            }
        }

        public EHTrainingController GetTrainingController() => CachedTrainingController;
    }
}


