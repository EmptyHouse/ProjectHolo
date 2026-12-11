using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.DataTables;
using EmptyHouseGames.ProjectHolo.GameplayEffects;
using EmptyHouseGames.ProjectHolo.Managers;
using UnityEngine;
using EmptyHouseGames.ProjectHolo.Network;

namespace EmptyHouseGames.ProjectHolo.Projectiles
{
    public class EHInaPortal : EHBaseProjectile, ITickable
    {
        private class InaPortalStateHolder : ActorStateHolder
        {
            public float SpriteRotation;
            public bool IsArmed;
            public EHNinomaeIna OwningIna;
        }
    
        private readonly int Anim_DestroyPortal = Animator.StringToHash("Destroy");
        private readonly int Anim_ExplodePortal = Animator.StringToHash("Explode");
    

        [SerializeField] private FHitData IdleHitData;
        [SerializeField] private FHitData ExplodeHitData;
        [SerializeField] private float RotationSpeed;

        private InaPortalStateHolder inaPortalStateHolder;

        private float r_SpriteRotation
        {
            get => inaPortalStateHolder.SpriteRotation;
            set => inaPortalStateHolder.SpriteRotation = value;
        }

        private bool r_IsArmed
        {
            get => inaPortalStateHolder.IsArmed;
            set => inaPortalStateHolder.IsArmed = value;
        }

        private EHNinomaeIna r_OwningIna
        {
            get => inaPortalStateHolder.OwningIna;
            set => inaPortalStateHolder.OwningIna = value;
        }

        protected override void Awake()
        {
            base.Awake();
            CachedAttackComponent.r_OnAttackEvent += OnPortalAttack;
            inaPortalStateHolder = actorStateHolder as InaPortalStateHolder;
        }

        protected override SceneComponentState InitializeActorStateHolder()
        {
            return new InaPortalStateHolder();
        }

        public void Tick()
        {
            if (!r_IsArmed) return;
            r_SpriteRotation += RotationSpeed * ActorDeltaTime;
            SpriteComponent.transform.localRotation = Quaternion.Euler(0, 0, r_SpriteRotation);
        }

        public override void OnSpawned()
        {
            base.OnSpawned();
            r_IsArmed = true;
            r_SpriteRotation = 0;
            CachedAttackComponent.SetDefaultHitData(IdleHitData);
            ActorStateMachine.ResetTrigger(Anim_DestroyPortal);
            ActorStateMachine.ResetTrigger(Anim_ExplodePortal);
            if (GetOwner() is EHNinomaeIna Ina)
            {
                r_OwningIna = Ina;
                r_OwningIna.AddPortal(this);
                r_OwningIna.CharacterDamageComponent.r_OnCharacterWasHit += OnInaWasHitEvent;
            }
        }

        public override void OnDespawned()
        {
            base.OnDespawned();
            SpriteComponent.gameObject.SetActive(true);
            r_OwningIna?.RemovePortal(this);
            r_OwningIna.CharacterDamageComponent.r_OnCharacterWasHit -= OnInaWasHitEvent;
            r_OwningIna = null;
        }

        public override void SetOwner(EHActor OwningActor)
        {
            base.SetOwner(OwningActor);
        }

        public void BeginDestroyPortal()
        {
            ActorStateMachine.SetTrigger(Anim_DestroyPortal);
            r_IsArmed = false;
        }

        public void BeginExplodePortal()
        {
            ActorStateMachine.SetTrigger(Anim_ExplodePortal);
            CachedAttackComponent.SetDefaultHitData(ExplodeHitData);
            r_IsArmed = false;
        }

        public void OnDespawnPortal()
        {
            EHGameInstance.Instance.SpawnPoolManager.DespawnObject(this);
        }

        private void OnPortalAttack()
        {
            if (r_OwningIna) r_OwningIna.RemovePortal(this);
        }

        private void OnInaWasHitEvent(FHitData HitData)
        {
            if (!r_OwningIna) return;
            EHHitstunEffect HitstunEffect =
                (EHHitstunEffect) r_OwningIna.EffectManagerComponent.GetFirstEffectOfType(EEffectType.HitStun);
            if (!HitstunEffect || HitstunEffect.r_WasBlocked) return;
            r_OwningIna.RemovePortal(this);
        }

        public override float GetActorAttackDirection()
        {
            return -r_OwningIna.r_Position.X + r_Position.X;
        }

        #region rollback state
        protected override System.Type BinaryStateType => typeof(InaPortalStateHolder);

        protected override void WriteStateFields(EHStateWriter Writer)
        {
            base.WriteStateFields(Writer);
            Writer.Write(inaPortalStateHolder.SpriteRotation, "SpriteRotation");
            Writer.Write(inaPortalStateHolder.IsArmed, "IsArmed");
            Writer.WriteRef(inaPortalStateHolder.OwningIna, "OwningIna");
        }

        protected override void ReadStateFields(EHStateReader Reader)
        {
            base.ReadStateFields(Reader);
            inaPortalStateHolder.SpriteRotation = Reader.ReadFloat();
            inaPortalStateHolder.IsArmed = Reader.ReadBool();
            inaPortalStateHolder.OwningIna = Reader.ReadRef<EHNinomaeIna>();
        }
        #endregion rollback state

        // Legacy holder path. Not used while UsesBinaryState is true; removed when the migration is finished
        public override void LoadStateHolder(EHStateHolder ReloadedState)
        {
            base.LoadStateHolder(ReloadedState);
            inaPortalStateHolder = ReloadedState as InaPortalStateHolder;
        }
    }
}