using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;


namespace EmptyHouseGames.ProjectHolo.AI
{
    public class EHAIController2_0 : EHBaseController
    {
        [SerializeField] 
        private List<EHAIState> AIStates;
        private Dictionary<int, EHAIState> AIStateMap = new Dictionary<int, EHAIState>();
        private EHAIState CurrentState;
        private EHBaseController CachedOpponentController;
        private EHPlayableCharacter CachedOpponentCharacter;

        protected virtual void InitializeStateMachine()
        {
            foreach (EHAIState State in AIStates)
            {
                EHAIState InstanceState = Instantiate(State);
                AIStateMap.Add(InstanceState.AIStateId, InstanceState);
            }
            SetAIState(AIStates[0].AIStateId);
        }

        public override void Tick()
        {
            base.Tick();
            CurrentState.OnStateTick();
        }

        public void SetAIState(int StateId)
        {
            if (!AIStateMap.ContainsKey(StateId))
            {
                Debug.LogWarning("Invalid State Id...");
                return;
            }

            if (CurrentState != null && CurrentState.AIStateId == StateId) return;
            
            CurrentState?.OnStateEnd();
            CurrentState = AIStateMap[StateId];
            CurrentState.OnStateBegin();
        }

        private void OnEffectRemoved(EEffectType EffectType)
        {
            
        }

        private void OnEffectAdded(EEffectType EffectType)
        {
            
        }

        private void OnCharacterWasHit(FHitData HitData)
        {
            int BlockChance = Random.Range(0, 100);
            if (BlockChance >= 10)
            {
                
            }
        }

        private void PerformActionForFrame(EButtonInput ButtonInput, int FrameDelay = 0)
        {
            AssignButtonInputAtFrame(CurrentFrame + FrameDelay, ButtonInput);
        }

        public void PerformGrab()
        {
            
        }

        public void PerformAirTech()
        {
            
        }

        public void PerformDashForward()
        {
            
        }

        public void PerformDashBack()
        {
            
        }

        public void PerformAttack(EButtonInput ButtonInput)
        {
            
        }

        public void PerformBlock()
        {
            
        }

        public void PerformBurst()
        {
            
        }
    }

    public class EHAIState : ScriptableObject
    {
        public int AIStateId;

        protected virtual void Awake()
        {
            AIStateId = Animator.StringToHash(name);
        }

        public virtual void OnStateBegin()
        {
            
        }

        public virtual void OnStateTick()
        {
            
        }

        public virtual void OnStateEnd()
        {
            
        }
    }

    public class EHIdleState : EHAIState
    {
        public int MinDelayTime = 0;
        public int MaxDelayTime = 0;
        
        
    }
    
    public class EHWakeUpState : EHAIState
    {
        
    }

    public class EHMoveTowardState : EHAIState
    {
        
    }
}



