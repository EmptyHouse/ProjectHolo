using System.Collections.Generic;
using UnityEngine;
using System;
using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.Controllers;
using EmptyHouseGames.ProjectHolo.DataTables;
using EmptyHouseGames.ProjectHolo.GameplayEffects;
using EmptyHouseGames.ProjectHolo.Managers;
using Random = UnityEngine.Random;

namespace EmptyHouseGames.ProjectHolo.AI
{
    public class EHAIStateMachine : MonoBehaviour
    {
        private readonly int AI_OpXOffset = Animator.StringToHash("OpXOffset");
        private readonly int AI_OpYOffset = Animator.StringToHash("OpYOffset");
        private readonly int AI_OpIsInAir = Animator.StringToHash("OpIsInAir");
        private readonly int AI_IsInHitstun = Animator.StringToHash("IsHitstun");
        private readonly int AI_IsBlocking = Animator.StringToHash("IsBlocking");
        private readonly int AI_IsInAir = Animator.StringToHash("IsInAir");
        private readonly int AI_IsTouchingWall = Animator.StringToHash("IsTouchingWall");
        
        [Serializable]
        private struct FProperty
        {
            public EPropertyType PropertyType;
            public string PropertyName;
        }

        [SerializeField] private EHAIState DefaultState;
        [SerializeField] private List<FProperty> PropertyList;
        [SerializeField] private EHAIState AnyState;
        [SerializeField] private List<EHAIState> AIStates;
        [SerializeField] private bool DebugAIStateMachine;
        
        private EHAIState CurrentState;
        private Dictionary<int, EHAIState> StateInstanceMap;
        private Dictionary<int, EHAIProperty> Properties;
        private const int TickRate = 10;
        private int TicksSinceLastUpdate = 0;

        private EHAIController2_0 CachedController;
        private EHPlayableCharacter CachedCharacter;
        private EHPlayableCharacter OpponentCharacter;
        private EHGameState CachedGameState;

        protected virtual void Start()
        {
            CachedController = GetComponent<EHAIController2_0>();
            CachedCharacter = CachedController.PossessedCharacter;
            CachedGameState = EHGameInstance.Instance.GameState;
            OpponentCharacter = CachedGameState.GetOpponentController(CachedController).PossessedCharacter;

            CachedCharacter.EffectManagerComponent.r_OnEffectAdded += OnEffectAdded;
            CachedCharacter.EffectManagerComponent.r_OnEffectRemoved += OnEffectRemoved;
            CachedGameState.OnCurrentGameStateChanged += OnMatchStateChanged;
            CachedCharacter.CharacterDamageComponent.OnCharacterHitEarly += OnCharacterWasHit;
            InitializeStateMachine();
        }

        public void TickStateMachine()
        {
            #if UNITY_EDITOR
            if (DebugAIStateMachine)
            {
                EHDebugUI.Instance.PrintMessage(ToString());
            }
            #endif
            if (++TicksSinceLastUpdate < TickRate) return;
            EvaluateState();
            TicksSinceLastUpdate = 0;
        }

        protected virtual void UpdateProperties()
        {
            FVector2 Offset = OpponentCharacter.GetLocation() - CachedCharacter.GetLocation();
            SetFloatValue(AI_OpXOffset, Offset.X);
            SetFloatValue(AI_OpYOffset, Offset.Y);
            SetBoolValue(AI_OpIsInAir, OpponentCharacter.MovementComponent.r_IsInAir);
            SetBoolValue(AI_IsInAir, CachedCharacter.MovementComponent.r_IsInAir);
        }

        public virtual void EvaluateState()
        {
            CurrentState.TickState(TicksSinceLastUpdate);
            EHTransition Transition = null;
            if (AnyState)
            {
                Transition = AnyState.EvaluateStateLeave();
            }
            Transition ??= CurrentState.EvaluateStateLeave();
            if (Transition == null) return;
            
            ResetTriggersInTransition(Transition);
            SetNewState(Transition.GetAIState().StateId);
        }

        private void ResetTriggersInTransition(EHTransition Transition)
        {
            foreach (EHCondition Condition in Transition.Conditions)
            {
                GetProperty(Condition.PropertyId).ResetValue();
            }
        }

        public void ResetToDefaultState()
        {
            SetNewState(DefaultState.StateId);
        }

        public void InitializeStateMachine()
        {
            StateInstanceMap = new Dictionary<int, EHAIState>();
            Properties = new Dictionary<int, EHAIProperty>();

            foreach (FProperty Property in PropertyList)
            {
                EHAIProperty NewProperty =
                    EHAIProperty.GeneratePropertyFromType(Property.PropertyType, Property.PropertyName);
                Properties.Add(NewProperty.PropertyId, NewProperty);
            }
            foreach (EHAIState State in AIStates)
            {
                EHAIState StateInstance = Instantiate(State);
                StateInstance.InitializeState(this);
                StateInstanceMap.Add(State.StateId, StateInstance);
            }
            SetNewState(DefaultState.StateId);
        }

        public void SetNewState(int StateId)
        {
            if (CurrentState && CurrentState.StateId == StateId) return;
            if (!StateInstanceMap.ContainsKey(StateId))
            {
                Debug.LogWarning($"State Id {StateId} was not found in our state machine");
                return;
            }
            if (CurrentState) CurrentState.OnStateExit();
            CurrentState = StateInstanceMap[StateId];
            CurrentState.OnStateEnter();
        }

        #region property getter/setter

        public EHAIProperty GetProperty(int PropertyId)
        {
            if (!Properties.ContainsKey(PropertyId))
            {
                Debug.LogWarning($"Property {PropertyId} Not Found");
            }
            return Properties[PropertyId];
        }

        public EHAIProperty GetProperty(string PropertyName)
        {
            return GetProperty(Animator.StringToHash(PropertyName));
        }
        
        public void SetBoolValue(int PropertyId, bool Value)
        {
            if (!Properties.ContainsKey(PropertyId))
            {
                Debug.LogWarning($"{PropertyId} not found!");
                return;
            }
            Properties[PropertyId].SetValue(Value ? 1f : 0f);
        }

        public void SetBoolValue(string PropertyName, bool Value) =>
            SetBoolValue(Animator.StringToHash(PropertyName), Value);

        public bool GetBoolValue(int PropertyId)
        {
            return false;
        }

        public void SetFloatValue(int PropertyId, float Value)
        {
            if (!Properties.ContainsKey(PropertyId))
            {
                Debug.LogWarning($"{PropertyId} not found!");
                return;
            }
            Properties[PropertyId].SetValue(Value);
        }

        public void SetFloatValue(string PropertyName, float Value) =>
            SetFloatValue(Animator.StringToHash(PropertyName), Value);

        public void SetIntValue(int PropertyId, int Value)
        {
            if (!Properties.ContainsKey(PropertyId))
            {
                Debug.LogWarning($"{PropertyId} not found!");
                return;
            }
            Properties[PropertyId].SetValue(Value);
        }

        public void SetIntValue(string PropertyName, int Value) =>
            SetIntValue(Animator.StringToHash(PropertyName), Value);

        public void SetTrigger(int PropertyId) => SetBoolValue(PropertyId, true);
        public void SetTrigger(string PropertyName) => SetTrigger(Animator.StringToHash(PropertyName));
        public void ResetTrigger(int PropertyId) => SetBoolValue(PropertyId, false);
        public void ResetTrigger(string PropertyName) => SetTrigger(Animator.StringToHash(PropertyName));
        #endregion
        
        #region events

        public void OnEffectAdded(EEffectType EffectType)
        {
            switch (EffectType)
            {
                case EEffectType.HitFreeze:
                    break;
            }
        }

        public void OnEffectRemoved(EEffectType EffectType)
        {
            switch (EffectType)
            {
                case EEffectType.HitFreeze:
                    break;
            }
        }

        public void OnMatchStateChanged(EHGameState.EMatchState MatchState, EHGameState.EMatchState OldMatchState)
        {
            switch (MatchState)
            {
                case EHGameState.EMatchState.InMatch:
                    
                    break;
            }
        }

        public void OnCharacterWasHit(FHitData HitData)
        {
            int BlockChance = Random.Range(0, 100);
            if (BlockChance > 10)
            {
                bool IsOpponentOnLeft = IsOpponentFacingLeft();
                EHBaseController.EButtonInput ButtonInput = CachedController.CurrentInput;
                ButtonInput |= IsOpponentOnLeft
                    ? EHBaseController.EButtonInput.Right
                    : EHBaseController.EButtonInput.Left;
                if (HitData.AttackHeight == EAttackHeight.Low)
                    ButtonInput |= EHBaseController.EButtonInput.Down;
                if (CachedController.CurrentInput == ButtonInput)
                {
                    return;
                }

                PerformAction(ButtonInput);
            }
        }
        #endregion
        
        #region command inputs
        public void PerformAction(EHBaseController.EButtonInput ActionToPerform, int DelayFrames = 0)
        {
            CachedController.AssignTrueButtonInputAtFrame(CachedGameState.r_CurrentFrame + DelayFrames, ActionToPerform);
        }
        
        // Direction 0 will jump straight up, -1 will jump away from opponent, 1 will jump toward
        public void PerformJump(int Direction = 0, int Delay = 0)
        {
            EHBaseController.EButtonInput Action = EHBaseController.EButtonInput.Up;
            bool IsOpponentLeft = IsOpponentFacingLeft();
            if (Direction > 0)
            {
                Action |= (IsOpponentLeft ? EHBaseController.EButtonInput.Right : EHBaseController.EButtonInput.Left);
            }
            else if (Direction < 0)
            {
                Action |= (IsOpponentLeft ? EHBaseController.EButtonInput.Left : EHBaseController.EButtonInput.Right); 
            }

            PerformAction(Action, Delay);
        }

        public void PerformDash(bool TowardOpponent, int Delay = 0)
        {
            float XPosition = OpponentCharacter.GetLocation().X - CachedCharacter.GetLocation().X;
            if (TowardOpponent) XPosition *= -1;
            EHBaseController.EButtonInput DashDirection = XPosition > 0 ? EHBaseController.EButtonInput.Right :
                EHBaseController.EButtonInput.Left;

            PerformAction(EHBaseController.EButtonInput.None, Delay);
            PerformAction(DashDirection, Delay + 1);
            PerformAction(EHBaseController.EButtonInput.None, Delay + 2);
            PerformAction(DashDirection, Delay + 3);
        }

        public void PerformBurst(int Delay = 0)
        {
            EHBaseController.EButtonInput BurstInput = EHBaseController.EButtonInput.FaceButtons;
            PerformAction(BurstInput, Delay);
        }

        public void PerformLightAttack(int Delay = 0)
        {
            PerformAction(EHBaseController.EButtonInput.Light, Delay);
        }

        public void PerformMediumAttack(int Delay = 0)
        {
            PerformAction(EHBaseController.EButtonInput.Medium, Delay);
        }

        public void PerformHeavyAttack(int Delay = 0)
        {
            PerformAction(EHBaseController.EButtonInput.Heavy, Delay);
        }

        public void PerformSpecialAttack(int Delay = 0)
        {
            PerformAction(EHBaseController.EButtonInput.Special, Delay);
        }

        public void PerformGrabAttack(int Delay = 0)
        {
            EHBaseController.EButtonInput GrabAction =
                EHBaseController.EButtonInput.Special | EHBaseController.EButtonInput.Light;
            PerformAction(GrabAction, Delay);
        }

        public void PerformQCFAttack(int AttackType, int Delay = 0)
        {
            
        }

        public void PerformQCBAttack(int AttackType, int Delay = 0)
        {
            
        }
        
        protected bool IsOpponentFacingLeft()
        {
            float XPosition = OpponentCharacter.GetLocation().X - CachedCharacter.GetLocation().X;
            return XPosition < 0f;
        }
        #endregion
        
        #region debug

        public override string ToString()
        {
            string PropertyString = "Properties:\n";
            foreach (var Property in Properties)
            {
                PropertyString += Property.Value.ToString() + '\n';
            }

            PropertyString += '\n';
            PropertyString += $"State: {CurrentState.name}\n";
            return PropertyString;
        }

        #endregion debug
    }
}

