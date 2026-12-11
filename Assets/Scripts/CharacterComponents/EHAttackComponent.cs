using UnityEngine;
using EmptyHouseGames.ProjectHolo.Network;
using UnityEngine.Events;
using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.Animation;
using EmptyHouseGames.ProjectHolo.DataTables;
using EmptyHouseGames.ProjectHolo.GameplayEffects;
using EmptyHouseGames.ProjectHolo.Hitbox;
using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.SpecialFX;

namespace EmptyHouseGames.ProjectHolo.CharacterComponent
{
    public enum EAttackType : byte
    {
        Normal = 0,
        Launcher = 1,
        Grab = 2,
        KnockDown = 3,
        Grounded = 4, // Only hits Grounded opponents
        NoHitstun = 5,
    }

    [RequireComponent(typeof(EHHitboxComponent))]
    public class EHAttackComponent : EHActorComponent, ISerializable, IRollbackState
    {
        protected class AttackStateHolder : EHStateHolder
        {
            public UnityAction OnAttackEvent;
        }
        [SerializeField] protected EHHitFX DefaultHitFX;
        // Callback whenever our character has initiated an attack
        public UnityAction r_OnAttackEvent;
        // The draw orders for our characters upon getting and receiving hits
        #region member variables
        [SerializeField, Tooltip("Our default hit data if there is no animation attached to our attack")]
        protected FHitData DefaultHitData;
        // Projectiles change their hit data during a match (SetDefaultHitData). InitialHitData is the prefab's own value
        private FHitData InitialHitData;
        private bool HasHitDataOverride;
        public EHCharacterAttackTable CachedAttackTable { get; protected set; }
        protected EHStateMachine CharacterAnimator;
        protected EHHitboxComponent CachedHitboxComponent;
        #endregion member variables

        protected AttackStateHolder attackStateHolder;
    
        #region monobehaviour methods
        protected override void Awake()
        {
            base.Awake();
            InitialHitData = DefaultHitData;
            CachedHitboxComponent = AssociatedActor.HitboxComponent;
            CachedHitboxComponent.OnHitboxEntered += OnHitboxEntered;
            CharacterAnimator = GetComponent<EHStateMachine>();
            attackStateHolder = new AttackStateHolder();
        }
        #endregion monobehaiour methods

        protected void GetHitDataFromCurrentAnimation(out FHitData outHitData)
        {
            if (CachedAttackTable == null)
            {
                outHitData = DefaultHitData;
                return;
            }

            AnimatorStateInfo StateInfo;
            CharacterAnimator.GetCurrentAnimationStateInfo(out StateInfo);
            CachedAttackTable.GetHitDataFromAnimationId(StateInfo.shortNameHash, StateInfo.normalizedTime, out outHitData);
        }

        public void SetCharacterAttackTable(EHCharacterAttackTable AttackTable)
        {
            CachedAttackTable = AttackTable;
        }

        private void OnHitboxEntered(EHHitbox Hitbox, EHHitbox OtherHitbox)
        {
            if (OtherHitbox.CachedHitboxComponent.GetActorOwner() == GetActorOwner()) return;
            OnAttack(Hitbox, OtherHitbox);
        }

        protected virtual bool OnAttack(EHHitbox Hitbox, EHHitbox OtherHitbox)
        {
            EHHitboxComponent OtherHitboxComponent = OtherHitbox.CachedHitboxComponent;
            if (!OtherHitboxComponent.DamageableComponent) return false;
            GetHitDataFromCurrentAnimation(out FHitData CharacterHitData);
            bool WasBlocked = ApplyDamageToOpponent(OtherHitboxComponent.DamageableComponent, ref CharacterHitData, out bool WasHitIgnored);
            if (WasHitIgnored) return false;
        
            EHEffectManagerComponent EffectManager = AssociatedActor.EffectManagerComponent;
            EHLocalGameMode GameMode = GetGameMode<EHLocalGameMode>();
            if (EffectManager)
            {
                EHHitFreezeEffect HitFreeze =
                    EHGameInstance.Instance.SpawnPoolManager.SpawnEffect(GameMode.DefaultHitFreezEffect);
                HitFreeze.SetDurationFrames(CharacterHitData.HitFreezeFrames);
                EffectManager.ApplyEffect(HitFreeze);
            }

            FVector2 HitPosition = Hitbox.GetOverlappingPoint(OtherHitbox);
            EHHitFX PrefabHitFX = CachedAttackTable ? CachedAttackTable.HitConfirmFX : DefaultHitFX;
            EHHitFX hitFX = AssociatedActor.SpawnActor(PrefabHitFX, HitPosition);
            hitFX?.StartHitFX(WasBlocked ? EHitFXType.HitBlocked : EHitFXType.HitConfirm);
        
            r_OnAttackEvent?.Invoke();
            return !WasBlocked;
        }

        public virtual bool ApplyDamageToOpponent(EHDamageableComponent DamageComponent, ref FHitData CharacterHitData, out bool WasHitIgnored)
        {
            WasHitIgnored = false;
            EHActor Owner = GetActorOwner();
            if (Owner is EHPlayableCharacter CharacterOwner)
            {
                float ComboHitScale = CharacterOwner.CharacterController.PlayerState.GetComboHitScale();
                CharacterHitData.Damage = (int)(ComboHitScale * CharacterHitData.Damage);
            }
            return DamageComponent.TakeDamage(this, ref CharacterHitData, out WasHitIgnored);
        }

        public void SetDefaultHitData(FHitData HitData)
        {
            DefaultHitData = HitData;
            HasHitDataOverride = true;
        }

        public bool UsesBinaryState => true;

        public void WriteState(EHStateWriter Writer)
        {
            Writer.WriteEvent(r_OnAttackEvent, "OnAttackEvent");
            // Characters never override their hit data, so most attack components only save the flag
            Writer.Write(HasHitDataOverride, "HasHitDataOverride");
            if (HasHitDataOverride) DefaultHitData.WriteState(Writer);
        }

        public void ReadState(EHStateReader Reader)
        {
            r_OnAttackEvent = Reader.ReadEvent<UnityAction>();
            HasHitDataOverride = Reader.ReadBool();
            if (HasHitDataOverride) DefaultHitData.ReadState(Reader);
            else DefaultHitData = InitialHitData;
        }

        // Legacy holder path. Not used while UsesBinaryState is true; removed when the migration is finished
        public EHStateHolder SaveStateHolder()
        {
            attackStateHolder.OnAttackEvent = r_OnAttackEvent;
            return attackStateHolder;
        }

        public void LoadStateHolder(EHStateHolder ReloadState)
        {
            attackStateHolder = ReloadState as AttackStateHolder;
            r_OnAttackEvent = attackStateHolder.OnAttackEvent;
        }
    }    
}