using System.Collections;
using System.Collections.Generic;
using Mono.Cecil.Cil;
using UnityEngine;
using UnityEngine.Events;

public class EHAttribute
{
    public UnityAction<int> OnAttributeUpdated;
    private string AttributeName;
    private int AttributeHash;
    private int Value;

    public EHAttribute(string AttributeName, int InitialValue)
    {
        this.AttributeName = AttributeName;
        this.AttributeHash = StringToHash(AttributeName);
        SetValue(InitialValue);
    }

    public void SetValue(int Value)
    {
        if (this.Value != Value)
        {
            this.Value = Value;
            OnAttributeUpdated?.Invoke(Value);
        }
    }

    public int GetCurrentValue() => Value;

    public int GetAttributeHash() => AttributeHash;

    public string GetAttributeName() => AttributeName;

    public static int StringToHash(string AttributeName)
    {
        return Animator.StringToHash(AttributeName);
    }
}

// We may want to merge this with the effects manager in the future
public class EHAbilitySystemComponent : EHActorComponent
{
    public Dictionary<int, EHAttribute> AttributeSet = new Dictionary<int, EHAttribute>();

    public void AddAttribute(string AttributeName, int InitialValue)
    {
        EHAttribute NewAttribute = new EHAttribute(AttributeName, InitialValue);
        if (AttributeSet.ContainsKey(NewAttribute.GetAttributeHash()))
        {
            Debug.LogWarning("The Attribute: " + AttributeName + " was already added to the attribute set");
            return;
        }

        AttributeSet.Add(NewAttribute.GetAttributeHash(), NewAttribute);
    }

    public void BindEventToAttributeUpdate(int AttributeHash, UnityAction<int> UpdateEvent)
    {
        if (!AttributeSet.ContainsKey(AttributeHash))
        {
            Debug.LogWarning("There is no attribute with the provided hash");
            return;
        }

        AttributeSet[AttributeHash].OnAttributeUpdated += UpdateEvent;
    }

    public void UnbindUpdateAttributeEvent(int AttributeHash, UnityAction<int> UpdateEvent)
    {
        if (!AttributeSet.ContainsKey(AttributeHash))
        {
            Debug.LogWarning("There is not attribute with the provided hash");
            return;
        }

        AttributeSet[AttributeHash].OnAttributeUpdated -= UpdateEvent;
    }
    
    
}
