using System;
using System.Collections.Generic;
using UnityEngine;


public class EHBoolTransitionCondition : EHTransitionCondition
{
    public override bool EvaluateCondition(AnimPropertyValue PropertyValue)
    {
        return (Value != 0) == PropertyValue.BoolValue;
    }
}

public class EHTriggerTransitionCondition : EHTransitionCondition
{
    public override bool EvaluateCondition(AnimPropertyValue PropertyValue)
    {
        return PropertyValue.BoolValue;
    }
}

public class EHFloatTransitionCondition : EHTransitionCondition
{
    public override bool EvaluateCondition(AnimPropertyValue PropertyValue)
    {
        switch (ConditionType)
        {
            case EConditionType.Greater: return PropertyValue.FloatValue > FloatValue;
            case EConditionType.Lesser: return PropertyValue.FloatValue < FloatValue;
            default: Debug.LogWarning("Unsupported Conditional Type for Float: " + ConditionType);
                return false;
        }
    }
}

public class EHIntTransitionCondition : EHTransitionCondition
{
    public override bool EvaluateCondition(AnimPropertyValue PropertyValue)
    {
        switch (ConditionType)
        {
            case EConditionType.Equal: return PropertyValue.IntValue == Value;
            case EConditionType.NotEqual: return PropertyValue.IntValue != Value;
            case EConditionType.Greater: return PropertyValue.IntValue > Value;
            case EConditionType.Lesser: return PropertyValue.IntValue < Value;
            default: Debug.LogWarning("Unsupported Conditional Type For Int: " + ConditionType);
                return false;
        }
    }
}

public class EHTransitionCondition
{
    public int PropertyId { get; set; }
    public EConditionType ConditionType { get; set; }
    public int Value { get; set; }
    public float FloatValue { get; set; }

    public virtual bool EvaluateCondition(AnimPropertyValue PropertyValue)
    {
        Debug.LogWarning($"ConditionType: { PropertyValue.PropertyType } is not supported");
        return false;
    }

    public static EHTransitionCondition CreateTransitionCondition(EPropertyType PropertyType)
    {
        switch (PropertyType)
        {
            case EPropertyType.Trigger:
                return new EHTriggerTransitionCondition();
            case EPropertyType.Bool:
                return new EHBoolTransitionCondition();
            case EPropertyType.Int:
                return new EHIntTransitionCondition();
            case EPropertyType.Float:
                return new EHFloatTransitionCondition();
        }
        Debug.LogWarning("CreateTransitionCondition - Invalid Parameter Type: " + PropertyType);
        return null;
    }
}

public class EHTransition
{
    // For debugging, this will 
    public string DebugName;
    public int StateId;
    public int ExitClipIndex;
    public bool HasExitTime;
    public List<EHTransitionCondition> Conditions = new List<EHTransitionCondition>();

    public bool EvaluateTransition(EHStateMachine StateMachine, EHState State)
    {
        foreach (EHTransitionCondition Condition in Conditions)
        {
            AnimPropertyValue Property = StateMachine.GetAnimProperty(Condition.PropertyId);
            if (!Condition.EvaluateCondition(Property))
            {
                return false;
            }
        }
        if (ExitClipIndex > 0 && State.GetCurrentIndex() != ExitClipIndex)
        {
            return false;
        }
        if (HasExitTime && !State.IsEndOfState())
        {
            return false;
        }

        foreach (EHTransitionCondition Condition in Conditions)
        {
            if (StateMachine.GetAnimProperty(Condition.PropertyId).PropertyType == EPropertyType.Trigger)
            {
                StateMachine.ResetTrigger(Condition.PropertyId);
            }
        }
        return true;
    }
}

public enum EStateType
{
    DefaultState,
    StateTransition,
}

[CreateAssetMenu(fileName = "ActorState", menuName = "StateMachine/ActorState", order = 1)]
public class EHState : ScriptableObject
{
    [SerializeField]
    protected AnimationClip[] Clips;
    protected int[] ClipHashIds;
    protected int[] ClipTimes;
    protected int CurrentIndex;
    private List<EHTransition> Transitions = new List<EHTransition>();

    // The current frame of our animation
    protected int CurrentTime;
    public EStateType StateType { get; protected set; }= EStateType.DefaultState;
    public int StateId { get; private set; }
    protected EHStateMachine StateMachine { get; private set; }
    

    protected virtual void Awake()
    {
        if (Clips == null || Clips.Length <= 0) return;
        DebugStringName = name;
        ClipTimes = new int[Clips.Length];
        ClipHashIds = new int[Clips.Length];
        for (int i = 0; i < Clips.Length; ++i)
        {
            ClipHashIds[i] = Animator.StringToHash(Clips[i].name);
            ClipTimes[i] = Mathf.RoundToInt(Clips[i].length / EHTime.FixedDeltaTime);
        }
    }

    protected void OnValidate()
    {
        StateId = Animator.StringToHash(name);
    }

    /// <summary>
    /// Called once when teh state is created. Any state initialization can be done here
    /// </summary>
    /// <param name="StateData"></param>
    public void InitializeState(EHStateMachine StateMachine, State StateData)
    {
        this.StateMachine = StateMachine;
        if (StateData.Transitions != null)
        {
            foreach (Transition Transition in StateData.Transitions)
            {
                EHTransition NewTransition = new EHTransition()
                {
                    DebugName = Transition.StateName,
                    StateId = Animator.StringToHash(Transition.StateName),
                    ExitClipIndex = Transition.ExitClipIndex,
                    HasExitTime = Transition.HasExitTime,
                };
                if (Transition.Conditions != null)
                {
                    foreach (Condition condition in Transition.Conditions)
                    {
                        int PropertyId = Animator.StringToHash(condition.PropertyName);
                        AnimPropertyValue animProperty = StateMachine.GetAnimProperty(PropertyId);
                        EHTransitionCondition Condition =
                            EHTransitionCondition.CreateTransitionCondition(animProperty.PropertyType);
                        Condition.PropertyId = PropertyId;
                        Condition.ConditionType = condition.ConditionType;
                        Condition.Value = Mathf.RoundToInt(condition.Value);
                        Condition.FloatValue = condition.Value;
                        NewTransition.Conditions.Add(Condition);
                    }
                }
                Transitions.Add(NewTransition);
            }
        }
    }
    
    /// <summary>
    /// Any state start up logic can be done here
    /// </summary>
    public virtual void OnStateEnter()
    {
        CurrentIndex = 0;
        CurrentTime = 0;
    }

    /// <summary>
    /// This will be called every frame of the currently active state
    /// </summary>
    /// <param name="AnimationHash"></param>
    /// <param name="AnimationTime"></param>
    public virtual void TickState(out int AnimationHash, out float AnimationTime)
    {
        CheckMoveToNextClip();
        AnimationHash = GetCurrentClipId();
        AnimationTime = GetNormalizedTime();
        ++CurrentTime;
    }

    protected virtual int GetCurrentClipId()
    {
        return ClipHashIds[CurrentIndex];
    }

    protected virtual void CheckMoveToNextClip()
    {
        if (CurrentTime == ClipTimes[CurrentIndex])
        {
            int OldIndex = CurrentIndex;
            CurrentIndex = (CurrentIndex + 1) % Clips.Length;
            if (OldIndex != CurrentIndex)
            {
                CurrentTime = 0;
            }
        }
    }

    /// <summary>
    /// Any state clean up can occur here
    /// </summary>
    public virtual void OnStateExit()
    {
        
    }

    public int GetCurrentIndex()
    {
        return CurrentIndex;
    }

    public virtual bool IsEndOfState()
    {
        return CurrentTime >= ClipTimes[CurrentIndex] && (CurrentIndex >= Clips.Length - 1);
    }

    protected virtual float GetNormalizedTime()
    {
        return (float)CurrentTime / ClipTimes[CurrentIndex];
    }

    public virtual int EvaluateExitState()
    {
        // Returns the first Transition to be evaluated to true
        EHTransition NextTransitions = EvaluateExitTransition();
        return NextTransitions?.StateId ?? 0;
    }

    protected EHTransition EvaluateExitTransition()
    {
        foreach (EHTransition Transition in Transitions)
        {
            if (Transition.EvaluateTransition(StateMachine, this))
            {
                return Transition;
            }
        }

        return null;
    }

    #region debug
    private string DebugStringName;

    public virtual string DebugString()
    {
        string DebugString = $"State Name: {DebugStringName}\nState Hash: {ClipHashIds[CurrentIndex]}\nState Time: {GetNormalizedTime():0.000}";
        return DebugString;
    }
    #endregion
}
