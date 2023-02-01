using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHEffectManagerComponent : EHActorComponent, ITickable
{
    // Serialize
    private List<EHEffect> ActiveEffects = new List<EHEffect>();

    public void ApplyEffect(EHEffect Effect)
    {
        Effect.InitializeEffect(this);
        Effect.OnBeginEffect();

        if (ActiveEffects.Count > 0 && Effect.ShouldReplaceEffect)
        {
            for (int i = 0; i < ActiveEffects.Count; ++i)
            {
                EHEffect OtherEffect = ActiveEffects[i];
                if (Effect.IsEffectSameType(OtherEffect))
                {
                    ActiveEffects[i] = Effect;
                    return;
                }
            }
        }
        ActiveEffects.Add(Effect);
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
        }

        if (ActiveEffects.Count == 0)
        {
            
        }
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

    #endregion override methods
}
