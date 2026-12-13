using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo.CharacterComponent;
using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.DataTables;
using EmptyHouseGames.ProjectHolo.GameplayEffects;
using EmptyHouseGames.ProjectHolo.Managers;
using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.Controllers
{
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
            StateDictionary.Add(EAIState.HitStunned, new HitStunnedState(this));
            StateDictionary.Add(EAIState.LongRangeAttack, new LongRangeAttack(this));
            StateDictionary.Add(EAIState.ShortRangeAttack, new ShortRangeAttack(this));
            PossessedCharacter.EffectManagerComponent.r_OnEffectAdded += OnEffectAdded;
            PossessedCharacter.EffectManagerComponent.r_OnEffectRemoved += OnEffectRemoved;
            EHGameInstance.Instance.GameState.OnCurrentGameStateChanged += OnMatchStateChanged;
            PossessedCharacter.CharacterDamageComponent.OnCharacterHitEarly += OnCharacterWasHit;
            SetNewState(EAIState.Idle);
        }
    
        #region override methods

        public override void Tick()
        {
            base.Tick();
            CurrentAIState.OnStateTick();
        }

        public override void TickInput()
        {
        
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
                SetNewState(EAIState.HitStunned);
            }
        }

        private void OnEffectRemoved(EEffectType EffectType)
        {
            if (EffectType == EEffectType.HitStun && IsCurrentStateType(EAIState.HitStunned))
            {
                SetNewState(EAIState.Combat);
            }
        }

        private void OnMatchStateChanged(EHGameState.EMatchState NewMatchState, EHGameState.EMatchState OldMatchState)
        {
            if (NewMatchState != EHGameState.EMatchState.InMatch)
            {
                SetNewState(EAIState.Idle);
            }
        }

        private void OnCharacterWasHit(FHitData HitData)
        {
            int BlockChance = Random.Range(0, 100);
            if (BlockChance > 10)
            {
                bool IsOpponentOnLeft = this.IsOpponentOnLeft();
                EButtonInput ButtonInput = CurrentInput;
                ButtonInput |= IsOpponentOnLeft ? EButtonInput.Right : EButtonInput.Left;
                if (HitData.AttackHeight == EAttackHeight.Low)
                    ButtonInput |= EButtonInput.Down;
                if (CurrentInput == ButtonInput)
                {
                    return;
                }
                AssignButtonInputAtFrame(CurrentFrame, ButtonInput);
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
            PerformActionForFrames(EButtonInput.Light, Delay);
        }

        private void PerformMediumAttack(int Delay = 0)
        {
            PerformActionForFrames(EButtonInput.Medium, Delay);
        }

        private void PerformHeavyAttack(int Delay = 0)
        {
            PerformActionForFrames(EButtonInput.Heavy, Delay);
        }

        private void PerformSpecialAttack(int Delay = 0)
        {
            EButtonInput SpecialAttack = EButtonInput.Special;
            PerformActionForFrames(SpecialAttack, Delay);
        }

        private void PerformBlock(bool EndBlock = false)
        {
            EButtonInput ButtonInput = IsOpponentOnLeft() ? EButtonInput.Right : EButtonInput.Left;
            PerformActionForFrames(ButtonInput, 2);
        }

        private void PerformDashForward(int Delay = 0)
        {
            float XPosition = OpponentCharacter.GetLocation().X - PossessedCharacter.GetLocation().X;
            EButtonInput DashDirection = XPosition > 0 ? EButtonInput.Right : EButtonInput.Left;

            PerformActionForFrames(EButtonInput.None, Delay);
            PerformActionForFrames(DashDirection, Delay + 1);
            PerformActionForFrames(EButtonInput.None, Delay + 2);
            PerformActionForFrames(DashDirection, Delay + 3);
        }

        private void PerformDashBack(int Delay = 0)
        {
            float XPosition = OpponentCharacter.GetLocation().X - PossessedCharacter.GetLocation().X;
            EButtonInput DashDirection = XPosition > 0 ? EButtonInput.Left : EButtonInput.Right;
        
            PerformActionForFrames(DashDirection, Delay);
            PerformActionForFrames(DashDirection, Delay + 2);
        }
    
        private void ResetControllerInput()
        {
            AssignButtonInputAtFrame(CurrentFrame, EButtonInput.None);
        }

        private void PerformJump(int Delay = 0, bool TowardOpponent = false)
        {
            EButtonInput Action = EButtonInput.Up;
            if (TowardOpponent)
            {
                bool IsOpponentLeft = IsOpponentOnLeft();
                Action |= (IsOpponentLeft ? EButtonInput.Left : EButtonInput.Right);
            }
            PerformActionForFrames(Action, Delay);
        }

        private void PerformBurst(int Delay = 0)
        {
            EButtonInput BurstInput = EButtonInput.Light | EButtonInput.Medium | EButtonInput.Heavy | EButtonInput.Special;
            PerformActionForFrames(BurstInput, Delay);
        }

        private void PerformActionForFrames(EButtonInput ActionToPerform, int DelayFrames = 0)
        {
            AssignButtonInputAtFrame(CurrentFrame + DelayFrames, ActionToPerform);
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
            LongRangeAttack,
            ShortRangeAttack,
            MoveToward,
            HitStunned,
        }


        private class AIState
        {
            protected EHAIController Controller;
            protected EHPlayableCharacter Character;
            protected EHCharacterInputComponent InputComponent;
            protected int DelayStateTimer = -1;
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
                if (DelayStateTimer >= 0 && --DelayStateTimer == 0)
                {
                    Controller.SetNewState(EAIState.Combat);
                }
            }

            protected float GetDistanceBetweenOpponent()
            {
                return Mathf.Abs(Controller.OpponentCharacter.GetLocation().X -
                                 Controller.PossessedCharacter.GetLocation().X);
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
                if (EHGameInstance.Instance.GameState.r_MatchState == EHGameState.EMatchState.InMatch)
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
                RandomDelayDecision = Random.Range(5, 15);
            }

            public override void OnStateTick()
            {
                base.OnStateTick();
                if (RandomDelayDecision-- <= 0)
                {
                    float XDistance = GetDistanceBetweenOpponent();
                    if (XDistance < 2.5f)
                    {
                        Controller.SetNewState(EAIState.ShortRangeAttack);
                        return;
                    }
                    int RandomState = Random.Range(0, 100);
                    EAIState NewState;
                    if (RandomState > 50)
                    {
                        NewState = EAIState.LongRangeAttack;
                    }
                    else
                    {
                        NewState = EAIState.MoveToward;
                    }
                    Controller.SetNewState(NewState);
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
                float XDistance = GetDistanceBetweenOpponent();
                if (XDistance > 6)
                {
                    Controller.PerformDashForward();
                }
            }

            public override void OnStateTick()
            {
                base.OnStateTick();
                EHPlayableCharacter PlayableCharacter = Controller.OpponentCharacter;
                float XDistance = GetDistanceBetweenOpponent();
                if (XDistance < 2.25f)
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

            public override void OnStateBegin()
            {
                base.OnStateBegin();
                if (Controller.PlayerState.IsBurstAvailable())
                {
                    if (Random.Range(0, 10) >= 4)
                    {
                        Controller.PerformBurst(Random.Range(10, 30));
                    }
                }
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

        private class LongRangeAttack : AIState
        {
            public LongRangeAttack(EHAIController Controller) : base(Controller)
            {
            
            }

            public override void OnStateBegin()
            {
                base.OnStateBegin();
                DelayStateTimer = 60;
                if (Random.Range(0, 10) > 7)
                {
                    Controller.PerformJump(5);
                    Controller.PerformSpecialAttack(Random.Range(15, 40));
                }
                else
                {
                    Controller.PerformSpecialAttack(Random.Range(5, 15));
                }
            }
        }

        private class ShortRangeAttack : AIState
        {
            private int DelayBetweenAttack;
            public ShortRangeAttack(EHAIController Controller) : base(Controller)
            {
            
            }

            public override void OnStateBegin()
            {
                base.OnStateBegin();
                bool IsOpponentInAir = Controller.OpponentCharacter.MovementComponent.r_IsInAir;
                if (IsOpponentInAir)
                {
                    int ShouldJump = Random.Range(0, 10);
                    if (ShouldJump > 7)
                    {
                        Controller.PerformJump();
                    }
                    else
                    {
                        Controller.PerformActionForFrames(EButtonInput.Down | EButtonInput.Medium);
                    }
                }
            }

            public override void OnStateTick()
            {
                base.OnStateTick();

                float XDistance = GetDistanceBetweenOpponent();
                if (XDistance > 3f)
                {
                    Controller.SetNewState(EAIState.Combat);
                }

                if (--DelayBetweenAttack <= 0)
                {
                    DelayBetweenAttack = Random.Range(10, 25);
                    int AttackToPerform = Random.Range(0, 3);
                    bool bIsOpponentInAir = Controller.OpponentCharacter.MovementComponent.r_IsInAir;

                    if (bIsOpponentInAir)
                    {
                        if (Random.Range(0, 10) > 6)
                        {
                            Controller.PerformJump(1, true);
                            Controller.PerformLightAttack(3);
                        }
                    }
                    else
                    {
                        EButtonInput AttackButton = EButtonInput.None;
                        if (AttackToPerform == 0) AttackButton = EButtonInput.Light;
                        if (AttackToPerform == 1) AttackButton = EButtonInput.Medium;
                        if (AttackToPerform == 2) AttackButton = EButtonInput.Heavy;
                        if (Random.Range(0, 4) > 1)
                        {
                            Controller.PerformActionForFrames(EButtonInput.Down, 1);
                            AttackButton |= EButtonInput.Down;
                        }
                        Controller.PerformActionForFrames(AttackButton, 2);

                    }
                
                }
            }
        }
    }
}