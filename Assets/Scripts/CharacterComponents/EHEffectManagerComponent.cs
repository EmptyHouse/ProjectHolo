using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class EHEffectManagerComponent : EHActorComponent, ITickable
{
    public UnityAction<EEffectType> OnEffectAdded;
    public UnityAction<EEffectType> OnEffectRemoved;
    // Serialize
    private List<EHEffect> ActiveEffects = new List<EHEffect>();

    public void ApplyEffect(EHEffect Effect)
    {
        Effect.InitializeEffect(this);
        Effect.OnBeginEffect();

        if (ActiveEffects.Count > 0)
        {
            for (int i = 0; i < ActiveEffects.Count; ++i)
            {
                EHEffect OtherEffect = ActiveEffects[i];
                if (Effect.IsEffectSameType(OtherEffect))
                {
                    switch (Effect.StackType)
                    {
                        case EStackType.Multiple:
                            
                            break;
                        case EStackType.SingleCount:
                            // If an effect of the same type is found we will replace it with the new effect
                            Destroy(ActiveEffects[i]);
                            ActiveEffects[i] = Effect;
                            return;
                        case EStackType.Stackable:
                            // If an effect of the same type is found we will increment the stack count
                            ((EHStackableEffect)OtherEffect).IncrementStack();
                            return;
                    }
                }
            }
        }
        AddEffect(Effect);
    }

    private void AddEffect(EHEffect Effect)
    {
        ActiveEffects.Add(Effect);
        OnEffectAdded?.Invoke(Effect.EffectType);
    }

    public void RemoveAllEffects()
    {
        foreach (EHEffect Effect in ActiveEffects)
        {
            Effect.OnEndEffect();
        }
        ActiveEffects.Clear();
    }

    public void RemoveEffect(EHEffect Effect, bool IgnoreEndEffect = false)
    {
        if (ActiveEffects.Contains(Effect))
        {
            ActiveEffects.Remove(Effect);
            Destroy(Effect);
        }

        if (!IgnoreEndEffect)
        {
            Effect.OnEndEffect();
            OnEffectRemoved?.Invoke(Effect.EffectType);
        }

        if (ActiveEffects.Count == 0)
        {
            
        }
    }

    public void RemoveEffectByType(EEffectType EffectType)
    {
        EHEffect EffectToRemove = null;
        foreach (EHEffect Effect in ActiveEffects)
        {
            if (Effect.EffectType == EffectType)
            {
                EffectToRemove = Effect;
                break;
            }
        }

        if (EffectToRemove != null)
        {
            RemoveEffect(EffectToRemove);
        }
    }

    public bool ContainsEffectOfType(EEffectType EffectType)
    {
        foreach (EHEffect Effect in ActiveEffects)
        {
            if (Effect.EffectType == EffectType) return true;
        }

        return false;
    }

    #region override methods
    public void Tick()
    {
        for (int i = ActiveEffects.Count - 1; i >= 0; --i)
        {
            EHEffect Effect = ActiveEffects[i];
            if (Effect.ReadyToRemove)
            {
                RemoveEffect(Effect);
                continue;
            }
            Effect.TickEffect();
        }
    }

    public MonoBehaviour BaseBehaviour => this;

    public List<EHEffect> GetActiveEffects() => ActiveEffects;

    public EHEffect GetFirstEffectOfType(EEffectType EffectType)
    {
        foreach (EHEffect Effect in ActiveEffects)
        {
            if (Effect.EffectType == EffectType)
            {
                return Effect;
            }
        }

        return null;
    }

    #endregion override methods
}
