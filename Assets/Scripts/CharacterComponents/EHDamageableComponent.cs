using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(EHHitboxComponent))]
public class EHDamageableComponent : EHActorComponent, ISerializable
{
    [System.Serializable]
    public class EHDamageableState : EHStateHolder
    {
        public int CurrentHealth;
    }

    public UnityAction OnDeadEvent;
    public UnityAction<FHitData> OnHealthUpdatedEvent;

    protected EHDamageableState damageState;
    public int MaxHealth = 100;
    public int Health 
    { 
        get => damageState.CurrentHealth; 
        protected set => damageState.CurrentHealth = value; 
    }
    
    protected EHCharacterAnimator CharacterAnimator;
    protected EHPhysics2D CachedPhysics { get; private set; }

    #region monobehaviour methods
    protected override void Awake()
    {
        base.Awake();
        damageState = InitializeDamageableState();
        Health = MaxHealth;
        CharacterAnimator = GetComponent<EHCharacterAnimator>();
        CachedPhysics = GetComponent<EHPhysics2D>();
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

    // Returns whether or not our damageable component should receive damage. False if not
    public virtual bool TakeDamage(EHAttackComponent AttackSource, FHitData HitData)
    {
        Health -= HitData.Damage;
        OnHealthUpdatedEvent?.Invoke(HitData);
        if (Health <= 0)
        {
            Health = 0;
            OnDeadEvent?.Invoke();
        }
        return true;
    }

    protected virtual EHDamageableState InitializeDamageableState()
    {
        return new EHDamageableState();
    }

    public void ResetDamageComponent()
    {
        Health = MaxHealth;
        OnHealthUpdatedEvent?.Invoke(new FHitData());
    }
}
