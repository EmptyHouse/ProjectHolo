using System.Collections.Generic;
using UnityEngine;

public class EHAIController : EHBaseController
{
    private EHBaseController OpponentController;
    private EHPlayableCharacter OpponentCharacter;
    private EAIState CurrentStateType = EAIState.None;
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
        StateDictionary.Add(EAIState.MoveToward, new MoveTowardState(this));
        StateDictionary.Add(EAIState.Combat, new CombatState(this));
        StateDictionary.Add(EAIState.Hitstunned, new HitStunnedState(this));
        PossessedCharacter.EffectManagerComponent.OnEffectAdded += OnEffectAdded;
        PossessedCharacter.EffectManagerComponent.OnEffectRemoved += OnEffectRemoved;
        SetNewState(EAIState.Idle);
    }
    #region override methods

    public override void Tick()
    {
        base.Tick();
        CurrentAIState.OnStateTick();
        EHDebugUI.Instance.PrintMessage("Current State: " + CurrentStateType);
    }

    private void SetNewState(EAIState AIState)
    {
        if (!StateDictionary.ContainsKey(AIState))
        {
            Debug.LogWarning("Could not find state of type: " + AIState);
            return;
        }
        AIState NewAIState = StateDictionary[AIState];
        if (CurrentAIState == NewAIState) return;

        if (CurrentAIState != null)
        {
            CurrentAIState.OnStateEnd();
        }

        CurrentAIState = NewAIState;
        CurrentStateType = AIState;
        CurrentAIState.OnStateBegin();
    }
    #endregion

    private void OnEffectAdded(EEffectType EffectType)
    {
        if (EffectType == EEffectType.HitStun)
        {
            SetNewState(EAIState.Hitstunned);
        }
    }

    private void OnEffectRemoved(EEffectType EffectType)
    {
        if (EffectType == EEffectType.HitStun && IsCurrentStateType(EAIState.Hitstunned))
        {
            SetNewState(EAIState.Combat);
        }
    }

    private bool IsCurrentStateType(EAIState StateType)
    {
        if (!StateDictionary.ContainsKey(StateType))
        {
            return false;
        }

        return CurrentAIState == StateDictionary[StateType];
    }
    
    #region actions
    private void PerformLightAttack(int Delay = 0)
    {
        PerformActionForFrames(EButtonInput.Light);
    }

    private void PerformMediumAttack()
    {
        PerformActionForFrames(EButtonInput.Medium);
    }

    private void PerformHeavyAttack()
    {
        PerformActionForFrames(EButtonInput.Heavy);
    }

    private void PerformSpecialAttack()
    {
        EButtonInput SpecialAttack = EButtonInput.Special;
        PerformActionForFrames(SpecialAttack);
    }

    private void PerformBlock(bool EndBlock = false)
    {
        EButtonInput ButtonInput = IsOpponentOnLeft() ? EButtonInput.Right : EButtonInput.Left;
        PerformActionForFrames(ButtonInput, 2);
    }

    private void PerformDashForward()
    {
        float XPosition = OpponentCharacter.GetLocation().X - PossessedCharacter.GetLocation().X;
        EButtonInput DashDirection = XPosition > 0 ? EButtonInput.Right : EButtonInput.Left;

        PerformActionForFrames(EButtonInput.None);
        PerformActionForFrames(DashDirection, 1);
        PerformActionForFrames(EButtonInput.None, 2);
        PerformActionForFrames(DashDirection, 3);
    }

    private void PerformDashBack()
    {
        float XPosition = OpponentCharacter.GetLocation().X - PossessedCharacter.GetLocation().X;
        EButtonInput DashDirection = XPosition > 0 ? EButtonInput.Left : EButtonInput.Right;
        
        PerformActionForFrames(DashDirection);
        PerformActionForFrames(DashDirection, 2);
    }
    
    private void ResetControllerInput()
    {
        AssignButtonInputAtFrame(EHGameInstance.Instance.GameState.CurrentFrame, EButtonInput.None);
    }

    private void PerformJump()
    {
        PerformActionForFrames(EButtonInput.Up);
    }

    private void PerformActionForFrames(EButtonInput ActionToPerform, ushort DelayFrames = 0)
    {
        EButtonInput CurrentInput = GetCurrentInputState();
        AssignButtonInputAtFrame(EHGameInstance.Instance.GameState.CurrentFrame + DelayFrames, ActionToPerform);
    }

    private bool IsOpponentOnLeft()
    {
        float XPosition = OpponentCharacter.GetLocation().X - PossessedCharacter.GetLocation().X;
        return XPosition < 0f;
    }
    #endregion actions

    private enum EAIState
    {
        None,
        Idle,
        Combat,
        MoveToward,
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
            //Controller.ResetControllerInput();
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
        public EHGameState.EMatchState CurrentMatchState;
        
        public IdleState(EHAIController Controller) : base(Controller)
        {
            
        }

        public override void OnStateTick()
        {
            base.OnStateTick();
            if (EHGameInstance.Instance.GameState.CurrentMatchState == EHGameState.EMatchState.InMatch)
            {
                Controller.SetNewState(EAIState.Combat);
            }
        }
    }

    private class CombatState : AIState
    {
        private int RandomDelayDecision;
        public CombatState(EHAIController Controller) : base(Controller)
        {
            
        }

        public override void OnStateBegin()
        {
            base.OnStateBegin();
            RandomDelayDecision = Random.Range(5, 30);
        }

        public override void OnStateTick()
        {
            base.OnStateTick();
            if (RandomDelayDecision-- <= 0)
            {
                Controller.SetNewState(EAIState.MoveToward);
            }
        }
    }

    private class MoveTowardState : AIState
    {
        public MoveTowardState(EHAIController Controller) : base(Controller)
        {
            
        }

        public override void OnStateBegin()
        {
            base.OnStateBegin();
            Controller.PerformDashForward();
        }

        public override void OnStateTick()
        {
            base.OnStateTick();
            EHPlayableCharacter PlayableCharacter = Controller.OpponentCharacter;
            float XDistance =
                Mathf.Abs(PlayableCharacter.GetLocation().X - Controller.PossessedCharacter.GetLocation().X);
            if (XDistance < 3f)
            {
                Controller.SetNewState(EAIState.Combat);
            }

            Controller.PerformActionForFrames(Controller.IsOpponentOnLeft() ? EButtonInput.Left : EButtonInput.Right,
                3);
        }
    }

    private class HitStunnedState : AIState
    {
        public HitStunnedState(EHAIController Controller) : base(Controller)
        {
            
        }

        public override void OnStateEnd()
        {
            base.OnStateEnd();
            int RandomDirection = Random.Range(0, 3);
            EButtonInput Direction = EButtonInput.None;
            if (RandomDirection == 1) Direction = EButtonInput.Right;
            else if (RandomDirection == 2) Direction = EButtonInput.Left;
            Direction |= EButtonInput.Light;
            Controller.PerformActionForFrames(Direction, 1);
        }
    }
}
