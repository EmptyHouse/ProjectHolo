using EmptyHouseGames.ProjectHolo;
using UnityEngine;

namespace EmptyHouseGames.Training
{
    // We may have to include something to swap between different types of controllers for our training mode in the future...
    public class EHTrainingController : EHBaseController
    {
        private EButtonInput ButtonInput;
        
        protected void Start()
        {
            OnTrainingSettingsSet();
            ((EHTrainingGameState)EHGameInstance.Instance.GameState).OnTrainingSettingsUpdated += OnTrainingSettingsSet;
        }

        public override void OnCharacterWasPossessed()
        {
            PossessedCharacter.DamageComponent.OnCharacterWasHit += OnCharacterWasHit;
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

        public void OnCharacterWasHit(FHitData HitData)
        {
            if (((EHTrainingGameState) EHGameInstance.Instance.GameState).BlockType == EOpponentBlock.None) return;
            EHBaseController OpponentController = GetOpponentController();
            if (!OpponentController)
            {
                Debug.LogWarning("Opponent Controller Not Found...");
                return;
            }

            FVector2 OpponentLocation = OpponentController.PossessedCharacter.r_Position;
            bool IsOpponentOnLeft = (PossessedCharacter.r_Position.X - OpponentLocation.X) > 0f;
            EButtonInput ButtonInput = CurrentInput;
            ButtonInput |= IsOpponentOnLeft ? EButtonInput.Right : EButtonInput.Left;
            if (HitData.AttackHeight == EAttackHeight.Low)
                ButtonInput |= EButtonInput.Down;
            if (CurrentInput == ButtonInput)
            {
                return;
            }
            AssignButtonInputAtFrame(CurrentFrame, ButtonInput);
            PossessedCharacter.CharacterInputComponent.OnPressedInputEvent(ButtonInput);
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
}
