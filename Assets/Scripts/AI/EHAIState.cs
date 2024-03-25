
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;


namespace EmptyHouseGames.ProjectHolo.AI
{
    [System.Serializable]
    public class EHCondition
    {
        public string PropertyName;
        public int PropertyId { get; private set; }
        public EConditionType ConditionType;
        public float Value;
        public void InitializeCondition() => PropertyId = Animator.StringToHash(PropertyName);
    }

    

    [System.Serializable]
    public class EHTransition
    {
        [System.Serializable]
        private struct FStateWeight
        {
            public float Weight;
            public EHAIState State;
        }
        [SerializeField]
        private List<FStateWeight> StateWeights;
        public bool HasExitTime;
        public List<EHCondition> Conditions;
        private float TotalWeight;

        public void InitializeTransition()
        {
            foreach (EHCondition Condition in Conditions)
            {
                Condition.InitializeCondition();
            }

            TotalWeight = 0;
            foreach (FStateWeight Weight in StateWeights)
                TotalWeight += Weight.Weight;
        }

        public EHAIState GetAIState()
        {
            float ChosenWeight = Random.Range(0f, TotalWeight);
            float CachedWeight = 0;
            foreach (FStateWeight Weight in StateWeights)
            {
                CachedWeight += Weight.Weight;
                if (CachedWeight >= ChosenWeight) return Weight.State;
            }

            return StateWeights[0].State;
        }
    }

    public enum EPropertyType
    {
        Bool,
        Int,
        Float,
        Trigger,
    }

    public enum EConditionType
    {
        Equal,
        NotEqual,
        Greater,
        Lesser
    }

    public class EHAIProperty
    {
        protected string DebugName;
        public int PropertyId { get; set; }

        public EHAIProperty(string PropertyName)
        {
            DebugName = PropertyName;
            PropertyId = Animator.StringToHash(PropertyName);
        }

        public virtual void SetValue(float Value) {}

        public virtual void ResetValue()
        {
        }

        public virtual bool CompareValue(EConditionType ConditionType, float Value)
        {
            return false;
        }

        public static EHAIProperty GeneratePropertyFromType(EPropertyType PropertyType, string PropertyName)
        {
            switch (PropertyType)
            {
                case EPropertyType.Trigger: 
                case EPropertyType.Bool: return new EHBoolProperty(PropertyName);
                case EPropertyType.Float: return new EHFloatProperty(PropertyName);
                case EPropertyType.Int: return new EHIntProperty(PropertyName);
            }

            return null;
        }
    }

    public class EHBoolProperty : EHAIProperty
    {
        private bool Value;

        public EHBoolProperty(string ParameterName) : base(ParameterName)
        {
        }

        public override void SetValue(float Value)
        {
            this.Value = Value != 0f;
        }

        public override bool CompareValue(EConditionType ConditionType, float Value)
        {
            switch (ConditionType)
            {
                
            }
            return this.Value == (Value != 0f);
        }

        public override string ToString()
        {
            return $"{DebugName}: {this.Value}";
        }
    }

    public class EHIntProperty : EHAIProperty
    {
        private int Value;

        public EHIntProperty(string PropertyName) : base(PropertyName)
        {
        }

        public override void SetValue(float Value)
        {
            this.Value = Mathf.RoundToInt(Value);
        }

        public override bool CompareValue(EConditionType ConditionType, float Value)
        {
            switch (ConditionType)
            {
                case EConditionType.Equal:
                    return this.Value == Mathf.RoundToInt(Value);
                case EConditionType.NotEqual:
                    return this.Value != Mathf.RoundToInt(Value);
                case EConditionType.Greater:
                    return this.Value > Mathf.RoundToInt(Value);
                case EConditionType.Lesser:
                    return this.Value < Mathf.RoundToInt(Value);
            }
            return false;
        }

        public override string ToString()
        {
            return $"{DebugName}: {Value}";
        }
    }

    public class EHFloatProperty : EHAIProperty
    {
        private float Value;

        public EHFloatProperty(string PropertyName) : base(PropertyName)
        {
        }
        
        public override void SetValue(float Value)
        {
            this.Value = Value;
        }

        public override bool CompareValue(EConditionType ConditionType, float Value)
        {
            switch (ConditionType)
            {
                case EConditionType.Greater:
                    return this.Value > Value;
                case EConditionType.Lesser:
                    return this.Value < Value;
            }
            return false;
        }

        public override string ToString()
        {
            return $"{DebugName}: {Value:0.00}";
        }
    }

    public class EHTriggerProperty : EHBoolProperty
    {
        public EHTriggerProperty(string PropertyName) : base(PropertyName)
        {
            
        }
    }

    public class EHAIState : ScriptableObject
    {
        protected EHAIStateMachine StateMachine;
        public int TotalFramesPassed { get; protected set; }
        [SerializeField] private int MinFramesToWait = 10;
        [SerializeField] private int MaxFramesToWait = 10;
        private int MaxFrames;
        public bool IsStateComplete { get; protected set; }
        public int StateId { get; private set; }
        [SerializeField]
        private List<EHTransition> Transitions;

        protected void OnValidate()
        {
            StateId = Animator.StringToHash(this.name);
        }

        public virtual void InitializeState(EHAIStateMachine StateMachine)
        {
            StateId = Animator.StringToHash(name);
            this.StateMachine = StateMachine;
            foreach (EHTransition Transition in Transitions)
            {
                Transition.InitializeTransition();
            }
        }
        
        public virtual void OnStateEnter()
        {
            TotalFramesPassed = 0;
            MaxFrames = Random.Range(MinFramesToWait, MaxFramesToWait);
        }

        public virtual void OnStateExit()
        {
            
        }

        public bool HasStateTimeEnded() => TotalFramesPassed > MaxFrames;

        public virtual void TickState(int FramesPassed)
        {
            TotalFramesPassed+=FramesPassed;
        }

        public void SetMaxTime(int MaxTime)
        {
            this.MaxFrames = MaxTime;
        }

        public EHTransition EvaluateStateLeave()
        {
            foreach (EHTransition Transition in Transitions)
            {
                EHTransition EvaluateTransition = Transition;
                if (Transition.HasExitTime && !HasStateTimeEnded()) continue;
                if (EvaluateTransitionConditions(Transition))
                {
                    return EvaluateTransition;
                }
            }
            return null;
        }

        private bool EvaluateTransitionConditions(EHTransition Transition)
        {
            foreach (EHCondition Condition in Transition.Conditions)
            {
                EHAIProperty Property = StateMachine.GetProperty(Condition.PropertyId);
                if (!Property.CompareValue(Condition.ConditionType, Condition.Value))
                {
                    return false;
                }
            }
            return true;
        }
    }
}