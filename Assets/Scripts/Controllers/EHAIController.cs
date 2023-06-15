using System.Collections.Generic;
using UnityEngine;

public class EHAIController : EHBaseController
{
    private EHBaseController OpponentController;
    private EHPlayableCharacter OpponentCharacter;
    private AIState CurrentAIState;

    private Dictionary<EAIState, AIState> StateDictionary = new Dictionary<EAIState, AIState>();

    private void Start()
    {
        EHGameState GameState = EHGameInstance.Instance.GameState;
        if (GameState == null)
        {
            Debug.LogWarning("GameState was null");
            return;
        }

        OpponentController = GameState.GetOpponentController(this);
        OpponentCharacter = OpponentController.PossessedCharacter;
        InitializeStates();
    }

    private void InitializeStates()
    {
        StateDictionary.Add(EAIState.Idle, new IdleState(this));
        StateDictionary.Add(EAIState.Combat, new CombatState(this));
        StateDictionary.Add(EAIState.Hitstunned, new HitStunnedState(this));
        SetNewState(EAIState.Idle);
    }
    #region override methods

    public override void Tick()
    {
        base.Tick();
        CurrentAIState.OnStateTick();
    }

    private void SetNewState(EAIState AIState)
    {
        AIState NewAIState = StateDictionary[AIState];
        if (CurrentAIState == NewAIState) return;

        if (CurrentAIState != null)
        {
            CurrentAIState.OnStateEnd();
        }

        CurrentAIState = NewAIState;
        CurrentAIState.OnStateBegin();
    }
    #endregion
    
    #region actions
    private void PerformLightAttack()
    {
        
    }

    private void PerformMediumAttack()
    {

    }

    private void PerformHeavyAttack()
    {
        
    }

    private void PerformSpecialAttack()
    {
        
    }

    private void PerformBlock()
    {
        
    }

    private void PerformDashForward()
    {
        float XPosition = OpponentCharacter.GetLocation().X - PossessedCharacter.GetLocation().X;
        EButtonInput DashDirection = XPosition > 0 ? EButtonInput.Right : EButtonInput.Left;
        
        PerformActionForFrames(DashDirection);
        PerformActionForFrames(DashDirection, 1, 2);
    }

    private void PerformDashBack()
    {
        float XPosition = OpponentCharacter.GetLocation().X - PossessedCharacter.GetLocation().X;
        EButtonInput DashDirection = XPosition > 0 ? EButtonInput.Left : EButtonInput.Right;
        
        PerformActionForFrames(DashDirection);
        PerformActionForFrames(DashDirection, 1, 2);
    }

    private void PerformJump()
    {
        PerformActionForFrames(EButtonInput.Up);
    }

    private void PerformActionForFrames(EButtonInput ActionToPerform, ushort Frames = 1, ushort DelayFrames = 0)
    {
        EButtonInput CurrentInput = GetCurrentInputState();
        CurrentInput = CurrentInput | ActionToPerform;
        AssignButtonInputAtFrame(EHGameInstance.Instance.GameState.CurrentFrame - DelayFrames, CurrentInput);
        EButtonInput CancelJumpInput = EButtonInput.All ^ ActionToPerform;
        CurrentInput &= CancelJumpInput;
        AssignButtonInputAtFrame(EHGameInstance.Instance.GameState.CurrentFrame - DelayFrames - Frames, CurrentInput);
    }
    #endregion actions

    private enum EAIState
    {
        Idle,
        Combat,
        Hitstunned,
    }

    
    
    private class AIState
    {
        protected EHAIController Controller;
        protected EHPlayableCharacter Character;
        protected EHCharacterInputComponent InputComponent;
        
        public AIState(EHAIController AIController)
        {
            Controller = AIController;
            Character = Controller.PossessedCharacter;
            InputComponent = Character.CharacterInputComponent;
        }

        public virtual void OnStateBegin()
        {
        }

        public virtual void OnStateEnd()
        {
        }

        public virtual void OnStateTick()
        {
        }
    }

    private class IdleState : AIState
    {
        public IdleState(EHAIController Controller) : base(Controller)
        {
            
        }
    }

    private class CombatState : AIState
    {
        public CombatState(EHAIController Controller) : base(Controller)
        {
            
        }
    }

    private class HitStunnedState : AIState
    {
        public HitStunnedState(EHAIController Controller) : base(Controller)
        {
            
        }
    }
}
