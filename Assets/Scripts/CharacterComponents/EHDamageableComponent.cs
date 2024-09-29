using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(EHHitboxComponent))]
public class EHDamageableComponent : EHActorComponent, ISerializable
{
    private static readonly int Anim_IsDead = Animator.StringToHash("IsDead");
    
    [System.Serializable]
    public class EHDamageableState : EHStateHolder
    {
        public int CurrentHealth;
    }

    public UnityAction<EHAttackComponent> OnDeadEvent;
    public UnityAction<FHitData> OnHealthUpdatedEvent;

    protected EHDamageableState damageState;
    [SerializeField] protected int MaxHealth = 100;
    public int GetMaxHealth() => MaxHealth;
    
    public int Health 
    { 
        get => damageState.CurrentHealth; 
        protected set => damageState.CurrentHealth = value; 
    }
    
    protected EHStateMachine CharacterAnimator;
    protected EHPhysics2D CachedPhysics { get; private set; }

    #region monobehaviour methods
    protected override void Awake()
    {
        base.Awake();
        damageState = InitializeDamageableState();
        Health = MaxHealth;
        CharacterAnimator = GetComponent<EHStateMachine>();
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
    public virtual bool TakeDamage(EHAttackComponent AttackSource, ref FHitData HitData, out bool WasHitIgnored)
    {
        WasHitIgnored = false;
        SetHealth(Health - HitData.Damage);
        OnHealthUpdatedEvent?.Invoke(HitData);
        if (Health <= 0)
        {
            SetHealth(0);
            OnDeadEvent?.Invoke(AttackSource);
        }
        return false;
    }

    protected void SetHealth(int Health)
    {
        this.Health = Health;
        CharacterAnimator?.SetBool(Anim_IsDead, this.Health <= 0);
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
