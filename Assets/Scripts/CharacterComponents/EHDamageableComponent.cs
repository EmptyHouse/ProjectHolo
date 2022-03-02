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
    }

    public UnityAction OnDeadEvent;
    public UnityAction<FHitData> OnHealthUpdatedEvent;

    protected EHDamageableState damageState;
    public int MaxHealth;
    public int Health 
    { 
        get => damageState.CurrentHealth; 
        private set => damageState.CurrentHealth = value; 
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
        // NOTE: We may want draw order to be in the PlayableCharacter instead
        CharacterAnimator.SetDrawOrder(EDrawLayer.BottomCharacter);
        return true;
    }

    protected virtual EHDamageableState InitializeDamageableState()
    {
        return new EHDamageableState();
    }
}
