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
