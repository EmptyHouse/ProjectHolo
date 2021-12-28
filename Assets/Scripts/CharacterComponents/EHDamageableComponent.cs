using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(EHHitboxComponent))]
public class EHDamageableComponent : EHBaseActorComponent, ISerializable
{
    [System.Serializable]
    public class EHDamageableState : EHStateHolder
    {
        public int CurrentHealth;
        public int RegenHealth;//The health that can be regenerated over time. 
    }

    private const int DamagedDrawOrder = 1;

    public UnityAction OnDeadEvent;
    public UnityAction<FHitData> OnHealthUpdatedEvent;

    protected EHDamageableState damageState;
    public int MaxHealth;
    public int Health { get { return damageState.CurrentHealth; } set { damageState.CurrentHealth = value; } }
    public EHCharacterAnimator CharacterAnimator;

    #region monobehaviour methods
    protected override void Awake()
    {
        base.Awake();
        damageState = new EHDamageableState();
        Health = MaxHealth;
        CharacterAnimator = GetComponent<EHCharacterAnimator>();
    }
    #endregion monobehaviour methods

    #region override methods
    public EHStateHolder SaveStateHolder()
    {
        return damageState;
    }

    public virtual void LoadStateHolder(EHStateHolder ReloadedState)
    {
        damageState = (EHDamageableState)ReloadedState;
    }
    #endregion override methods

    public virtual void TakeDamage(FHitData HitData)
    {
        Health -= HitData.Damage;
        OnHealthUpdatedEvent?.Invoke(HitData);
        if (Health <= 0)
        {
            Health = 0;
            OnDeadEvent?.Invoke();
        }
        CharacterAnimator.SetDrawOrder(DamagedDrawOrder);
        CharacterAnimator.ApplyHitFreeze(HitData.HitFreezeFrames);
    }
}
