using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(EHHitboxComponent))]
public class EHDamageableComponent : MonoBehaviour, ISerializable
{
    public UnityAction OnDeadEvent;
    public UnityAction<FHitData> OnHealthUpdatedEvent;

    [System.Serializable]
    public class DamageableState : EHStateHolder
    {
        public int CurrentHealth;
        public int RegenHealth;//The health that can be regenerated over time. 
    }

    private DamageableState damageState = new DamageableState();
    public int MaxHealth;
    public int Health { get { return damageState.CurrentHealth; } set { damageState.CurrentHealth = value; } }

    #region monobehaviour methods
    private void Awake()
    {
        Health = MaxHealth;
    }
    #endregion monobehaviour methods

    #region override methods
    public EHStateHolder SaveStateHolder()
    {
        return damageState;
    }

    public void LoadStateHolder(EHStateHolder ReloadedState)
    {
        damageState = (DamageableState)ReloadedState;
    }
    #endregion override methods

    public void TakeDamage(FHitData HitData)
    {
        Health -= HitData.Damage;
        OnHealthUpdatedEvent?.Invoke(HitData);
        if (Health <= 0)
        {
            Health = 0;
            OnDeadEvent?.Invoke();
            Debug.Log(name + " FUCKING DIED");
        }
    }
}
