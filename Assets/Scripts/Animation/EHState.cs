using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace EmptyHouseGames.ProjectHolo.Animation
{
    public class EHBoolTransitionCondition : EHTransitionCondition
{
    public EHBoolTransitionCondition(Condition condition) : base(condition)
    {
        
    }
    
    public override bool EvaluateCondition(AnimPropertyValue PropertyValue)
    {
        return (Value != 0) == PropertyValue.BoolValue;
    }
}

public class EHTriggerTransitionCondition : EHTransitionCondition
{
    public EHTriggerTransitionCondition(Condition condition) : base(condition)
    {
        
    }
    
    public override bool EvaluateCondition(AnimPropertyValue PropertyValue)
    {
        return PropertyValue.BoolValue;
    }
}

public class EHFloatTransitionCondition : EHTransitionCondition
{
    public EHFloatTransitionCondition(Condition condition) : base(condition)
    {
    
    }
    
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
    public EHIntTransitionCondition(Condition condition) : base(condition)
    {
        
    }
    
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
    public int PropertyId { get; }
    public EConditionType ConditionType { get; }
    public int Value { get; }
    public float FloatValue { get; }

    public EHTransitionCondition(Condition condition)
    {
        PropertyId = Animator.StringToHash(condition.PropertyName);
        ConditionType = condition.ConditionType;
        Value = Mathf.RoundToInt(condition.Value);
        FloatValue = condition.Value;
    }
    
    public virtual bool EvaluateCondition(AnimPropertyValue PropertyValue)
    {
        Debug.LogWarning($"ConditionType: { PropertyValue.PropertyType } is not supported");
        return false;
    }

    public static EHTransitionCondition CreateTransitionCondition(EHStateMachine StateMachine, Condition condition)
    {
        int PropertyId = Animator.StringToHash(condition.PropertyName);
        EPropertyType PropertyType = StateMachine.GetAnimProperty(PropertyId).PropertyType;
        
        switch (PropertyType)
        {
            case EPropertyType.Trigger:
                return new EHTriggerTransitionCondition(condition);
            case EPropertyType.Bool:
                return new EHBoolTransitionCondition(condition);
            case EPropertyType.Int:
                return new EHIntTransitionCondition(condition);
            case EPropertyType.Float:
                return new EHFloatTransitionCondition(condition);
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

    public EHTransition(Transition transition, EHStateMachine StateMachine)
    {
        DebugName = transition.StateName;
        StateId = Animator.StringToHash(transition.StateName);
        ExitClipIndex = transition.ExitClipIndex;
        HasExitTime = transition.HasExitTime;
        if (transition.Conditions == null) return;
        
        foreach (Condition condition in transition.Conditions)
        {
            EHTransitionCondition Condition =
                EHTransitionCondition.CreateTransitionCondition(StateMachine, condition);
            Conditions.Add(Condition);
        }
    }

    public bool EvaluateExitConditions(EHStateMachine StateMachine)
    {
        foreach (EHTransitionCondition Condition in Conditions)
        {
            AnimPropertyValue Property = StateMachine.GetAnimProperty(Condition.PropertyId);
            if (!Condition.EvaluateCondition(Property))
            {
                return false;
            }
        }
        return true;
    }

    public void ResetTriggerVariables(EHStateMachine StateMachine)
    {
        foreach (EHTransitionCondition Condition in Conditions)
        {
            if (StateMachine.GetAnimProperty(Condition.PropertyId).PropertyType == EPropertyType.Trigger)
            {
                StateMachine.ResetTrigger(Condition.PropertyId);
            }
        }
    }

    public override string ToString()
    {
        return $"Exit State: {DebugName} | HasExitTime: {HasExitTime.ToString()}";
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
    [System.Serializable]
    protected struct FPropertyData
    {
        public string PropertyName;
        [HideInInspector]
        public int PropertyId;
    }
    [SerializeField] protected FPropertyData[] ConsumeTriggersOnEnter = Array.Empty<FPropertyData>();
    [SerializeField] protected FPropertyData[] ActivateBoolsOnEnter = Array.Empty<FPropertyData>();
    [SerializeField] protected EHClipData[] ClipDataList; 
    public bool DoNotCache;
    [SerializeField] private bool isGrabState;
    public bool IsGrabState => isGrabState;

    protected int CurrentIndex = -1;
    private List<EHTransition> Transitions = new List<EHTransition>();
    public UnityAction OnStateEnterDel;
    public UnityAction OnStateExitDel;

    public EStateType StateType { get; protected set; } = EStateType.DefaultState;
    [HideInInspector] public int StateId;
    protected EHStateMachine StateMachine { get; private set; }
    

    protected virtual void Awake()
    {
        for (int i = 0; i < ConsumeTriggersOnEnter.Length; ++i)
        {
            ConsumeTriggersOnEnter[i].PropertyId = Animator.StringToHash(ConsumeTriggersOnEnter[i].PropertyName);
        }

        for (int i = 0; i < ActivateBoolsOnEnter.Length; ++i)
        {
            ActivateBoolsOnEnter[i].PropertyId = Animator.StringToHash(ActivateBoolsOnEnter[i].PropertyName);
        }
    }

    private void OnValidate()
    {
        StateId = Animator.StringToHash(name);
    }

    /// <summary>
    /// Called once when teh state is created. Any state initialization can be done here
    /// </summary>
    /// <param name="StateData"></param>
    public void InitializeState(EHStateMachine StateMachine, State StateData)
    {
        StateId = Animator.StringToHash(StateData.StateName);
        this.StateMachine = StateMachine;
        DebugStringName = StateData.StateName;
        if (ClipDataList != null)
        {
            foreach (EHClipData ClipData in ClipDataList)
            {
                ClipData.InitializeClipData(StateMachine);
            }
        }
        
        if (StateData.Transitions != null)
        {
            foreach (Transition Transition in StateData.Transitions)
            {
                EHTransition NewTransition = new EHTransition(Transition, StateMachine);
                Transitions.Add(NewTransition);
            }
        }
    }
    
    /// <summary>
    /// Any state start up logic can be done here
    /// </summary>
    public virtual void OnStateEnter()
    {
        foreach (var PropertyToConsume in ConsumeTriggersOnEnter)
        {
            StateMachine.CancelBufferedInputByPropertyId(PropertyToConsume.PropertyId);
        }

        foreach (var PropertyToActivate in ActivateBoolsOnEnter)
        {
            StateMachine.SetBool(PropertyToActivate.PropertyId, true);
        }
        SetClipIndex(0);
        OnStateEnterDel?.Invoke();
    }

    private void SetClipIndex(int ClipIndex)
    {
        if (CurrentIndex == ClipIndex) return;
        if (CurrentIndex >= 0 && ClipDataList != null)
        {
            ClipDataList[CurrentIndex].OnClipEnd();
        }
        CurrentIndex = ClipIndex;
        if (CurrentIndex >= ClipDataList.Length)
        {
            Debug.Log($"CurrentIndex: {CurrentIndex.ToString()}");
        }
        if (CurrentIndex >= 0)
        {
            ClipDataList[CurrentIndex].OnClipBegin();
        }
    }

    /// <summary>
    /// This will be called every frame of the currently active state
    /// </summary>
    /// <param name="AnimationHash"></param>
    /// <param name="AnimationTime"></param>
    public void TickState()
    {
        CheckMoveToNextClip();
        ClipDataList[CurrentIndex].TickClipTime();
    }

    public void GetClipData(out int AnimationHash, out float AnimationTime)
    {
        ClipDataList[CurrentIndex].GetClipData(out AnimationHash, out AnimationTime);
    }

    public void GetClipFrame(out int AnimationHash, out int ClipFrame)
    {
        ClipDataList[CurrentIndex].GetClipFrame(out AnimationHash, out ClipFrame);
    }

    private void CheckMoveToNextClip()
    {
        if (ClipDataList[CurrentIndex].IsEndOfClip())
        {
            SetClipIndex(CurrentIndex + 1);
        }
    }

    /// <summary>
    /// Any state clean up can occur here
    /// </summary>
    public virtual void OnStateExit()
    {
        SetClipIndex(-1);
        foreach (var PropertyToDisable in ActivateBoolsOnEnter)
        {
            StateMachine.SetBool(PropertyToDisable.PropertyId, false);
        }
        OnStateExitDel?.Invoke();
    }

    private int GetCurrentIndex()
    {
        return CurrentIndex;
    }

    private bool IsEndOfState()
    {
        return (CurrentIndex >= ClipDataList.Length - 1) && ClipDataList[CurrentIndex].IsEndOfClip();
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
            if (Transition.EvaluateExitConditions(StateMachine))
            {
                if (Transition.ExitClipIndex >= 0 && GetCurrentIndex() != Transition.ExitClipIndex)
                {
                    continue;
                }

                if (Transition.HasExitTime && !IsEndOfState())
                {
                    continue;
                }

                Transition.ResetTriggerVariables(StateMachine);
                return Transition;
            }
        }
        return null;
    }

    public void GetStateReloadData(out int CurrentStateClipIndex, out int CurrentClipFrame, out int CurrentClipIndex)
    {
        CurrentStateClipIndex = CurrentIndex;
        CurrentClipFrame = ClipDataList[CurrentIndex].CurrentTime;
        CurrentClipIndex = ClipDataList[CurrentIndex].CurrentClipIndex;
    }
    

    public void LoadStateReloadData(int CurrentStateClipIndex, int CurrentClipFrame, int CurrentClipIndex)
    {
        
        CurrentIndex = CurrentStateClipIndex;
        ClipDataList[CurrentIndex].CurrentTime = CurrentClipFrame;
        ClipDataList[CurrentIndex].CurrentClipIndex = CurrentClipIndex;
    }

    public void ResetStateForReload()
    {
        ClipDataList[CurrentIndex].CurrentTime = 0;
        ClipDataList[CurrentIndex].CurrentClipIndex = 0;
        CurrentIndex = -1;
    }

    #region debug
    private string DebugStringName;

    public virtual string DebugString()
    {
        
        string DebugString = $"State Name: {DebugStringName}\nState Hash: {0}\nState Time: {0:0.000}";
        return DebugString;
    }
    #endregion
}
}

