using EmptyHouseGames.ProjectHolo.Animation;
using EmptyHouseGames.ProjectHolo.DataTables;
using EmptyHouseGames.ProjectHolo.Hitbox;
using EmptyHouseGames.ProjectHolo.Physics;
using UnityEngine;
using EmptyHouseGames.ProjectHolo.Network;
using UnityEngine.Events;


namespace EmptyHouseGames.ProjectHolo.CharacterComponent
{
    [RequireComponent(typeof(EHHitboxComponent))]
    public class EHDamageableComponent : EHActorComponent, ISerializable, IRollbackState
    {
        private static readonly int Anim_IsDead = Animator.StringToHash("IsDead");
    
        [System.Serializable]
        protected class DamageableStateHolder : EHStateHolder
        {
            public int CurrentHealth;
            public UnityAction<EHAttackComponent> OnDeadEvent;
            public UnityAction<FHitData> OnHealthUpdatedEvent;
        }

        public UnityAction<EHAttackComponent> r_OnDeadEvent;
        public UnityAction<FHitData> r_OnHealthUpdatedEvent;

        protected DamageableStateHolder damageStateHolder;
        [SerializeField] protected int MaxHealth = 100;
        public int GetMaxHealth() => MaxHealth;
    
        public int r_Health 
        { 
            get => damageStateHolder.CurrentHealth; 
            protected set => damageStateHolder.CurrentHealth = value; 
        }

    
        protected EHStateMachine CharacterAnimator;
        protected EHPhysics2D CachedPhysics { get; private set; }

        #region monobehaviour methods
        protected override void Awake()
        {
            base.Awake();
            damageStateHolder = InitializeDamageableState();
            r_Health = MaxHealth;
            CharacterAnimator = GetComponent<EHStateMachine>();
            CachedPhysics = GetComponent<EHPhysics2D>();
        }
        #endregion monobehaviour methods

        #region override methods
        public bool UsesBinaryState => true;

        public virtual void WriteState(EHStateWriter Writer)
        {
            Writer.Write(damageStateHolder.CurrentHealth, "CurrentHealth");
            Writer.WriteEvent(r_OnDeadEvent, "OnDeadEvent");
            Writer.WriteEvent(r_OnHealthUpdatedEvent, "OnHealthUpdatedEvent");
        }

        public virtual void ReadState(EHStateReader Reader)
        {
            damageStateHolder.CurrentHealth = Reader.ReadInt();
            r_OnDeadEvent = Reader.ReadEvent<UnityAction<EHAttackComponent>>();
            r_OnHealthUpdatedEvent = Reader.ReadEvent<UnityAction<FHitData>>();
        }

        // Legacy holder path. Not used while UsesBinaryState is true; removed when the migration is finished
        public virtual EHStateHolder SaveStateHolder()
        {
            damageStateHolder.OnDeadEvent = r_OnDeadEvent;
            damageStateHolder.OnHealthUpdatedEvent = r_OnHealthUpdatedEvent;
            return damageStateHolder;
        }

        public virtual void LoadStateHolder(EHStateHolder ReloadedState)
        {
            damageStateHolder = (DamageableStateHolder)ReloadedState;
            r_OnDeadEvent = damageStateHolder.OnDeadEvent;
            r_OnHealthUpdatedEvent = damageStateHolder.OnHealthUpdatedEvent;
        }
        #endregion override methods

        // Returns whether our damageable component should receive damage. False if not
        public virtual bool TakeDamage(EHAttackComponent AttackSource, ref FHitData HitData, out bool WasHitIgnored)
        {
            WasHitIgnored = false;
            SetHealth(r_Health - HitData.Damage);
            r_OnHealthUpdatedEvent?.Invoke(HitData);
            if (r_Health <= 0)
            {
                SetHealth(0);
                r_OnDeadEvent?.Invoke(AttackSource);
            }
            return false;
        }

        protected void SetHealth(int Health)
        {
            r_Health = Health;
            CharacterAnimator?.SetBool(Anim_IsDead, this.r_Health <= 0);
        }

        protected virtual DamageableStateHolder InitializeDamageableState()
        {
            return new DamageableStateHolder();
        }

        public void ResetDamageComponent()
        {
            r_Health = MaxHealth;
            r_OnHealthUpdatedEvent?.Invoke(new FHitData());
        }
    }
}