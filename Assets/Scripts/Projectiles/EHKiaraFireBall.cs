using EmptyHouseGames.ProjectHolo.DataTables;
using EmptyHouseGames.ProjectHolo.Hitbox;
using EmptyHouseGames.ProjectHolo.Managers;
using UnityEngine;
using EmptyHouseGames.ProjectHolo.Network;

namespace EmptyHouseGames.ProjectHolo.Projectiles
{
    public class EHKiaraFireBall : EHBaseProjectile, ITickable
    {
        private class KiaraFireBallStateHolder : ActorStateHolder
        {
            public int CurrentHits;
            public int FramesRemaining;
            public FVector2 CachedVelocity;
            public bool IsHitboxActive;
        }
    
        private readonly int Anim_DestroyFireBall = Animator.StringToHash("Destroy");
        [SerializeField] private int MaxHits;
        [SerializeField] private int DelayBetweenHits;
        [SerializeField] private EHHitbox[] Hitboxes;

        private KiaraFireBallStateHolder kiaraFireBallStateHolder;

        private int r_CurrentHits
        {
            get => kiaraFireBallStateHolder.CurrentHits;
            set => kiaraFireBallStateHolder.CurrentHits = value;
        }
        private int r_FramesRemaining
        {
            get => kiaraFireBallStateHolder.FramesRemaining;
            set => kiaraFireBallStateHolder.FramesRemaining = value;
        }

        private FVector2 r_CachedVelocity
        {
            get => kiaraFireBallStateHolder.CachedVelocity;
            set => kiaraFireBallStateHolder.CachedVelocity = value;
        }

        private bool r_IsHitboxActive
        {
            get => kiaraFireBallStateHolder.IsHitboxActive;
            set => kiaraFireBallStateHolder.IsHitboxActive = value;
        }
    
        protected override void Awake()
        {
            base.Awake();
            CachedAttackComponent.r_OnAttackEvent += OnFireballWasHit;
            DamageComponent.r_OnHealthUpdatedEvent += OnHealthUpdatedEvent;
            kiaraFireBallStateHolder = actorStateHolder as KiaraFireBallStateHolder;
        }

        protected override SceneComponentState InitializeActorStateHolder()
        {
            return new KiaraFireBallStateHolder();
        }

        public void Tick()
        {
            if (CheckOutsideWorldBounds())
            {
                OnDespawnFireball();
                return;
            }

            if (r_FramesRemaining > 0)
            {
                r_FramesRemaining--;
                if (r_FramesRemaining <= 0)
                {
                    SetHitboxesActive(true);
                    ActorPhysics.r_Velocity = r_CachedVelocity;
                }
            }
        }

        public override void OnSpawned()
        {
            base.OnSpawned();
            SetHitboxesActive(true);
            r_FramesRemaining = 0;
            r_CurrentHits = 0;
            AudioActorComponent.PlayAudioClipById("burn");
        }

        private void OnHealthUpdatedEvent(FHitData HitData)
        {
            OnFireballWasHit();
        }

        public void OnDespawnFireball()
        {
            ActorStateMachine.ResetToDefault();
            EHGameInstance.Instance.SpawnPoolManager.DespawnObject(this);;
        }

        private void OnFireballWasHit()
        {
            ++r_CurrentHits;
            if (r_CurrentHits >= MaxHits)
            {
                StartFireBallDestroy();
                return;
            }

            SetHitboxesActive(false);
            ActorPhysics.r_Velocity = FVector2.Zero;
            r_FramesRemaining = DelayBetweenHits;
        }

        public override void OnLaunchProjectile(FVector2 LaunchDirection)
        {
            base.OnLaunchProjectile(LaunchDirection);
            r_CachedVelocity = ActorPhysics.r_Velocity;
        }

        private void StartFireBallDestroy()
        {
            ActorStateMachine.SetTrigger(Anim_DestroyFireBall);
            ActorPhysics.r_Velocity = FVector2.Zero;
            SetHitboxesActive(false);
        }

        private void SetHitboxesActive(bool Active)
        {
            foreach (EHHitbox Hitbox in Hitboxes)
            {
                Hitbox.gameObject.SetActive(Active);
            }

            r_IsHitboxActive = Active;
        }

        #region rollback state
        protected override System.Type BinaryStateType => typeof(KiaraFireBallStateHolder);

        protected override void WriteStateFields(EHStateWriter Writer)
        {
            base.WriteStateFields(Writer);
            Writer.Write(kiaraFireBallStateHolder.CurrentHits, "CurrentHits");
            Writer.Write(kiaraFireBallStateHolder.FramesRemaining, "FramesRemaining");
            Writer.Write(kiaraFireBallStateHolder.CachedVelocity, "CachedVelocity");
            Writer.Write(kiaraFireBallStateHolder.IsHitboxActive, "IsHitboxActive");
        }

        protected override void ReadStateFields(EHStateReader Reader)
        {
            base.ReadStateFields(Reader);
            kiaraFireBallStateHolder.CurrentHits = Reader.ReadInt();
            kiaraFireBallStateHolder.FramesRemaining = Reader.ReadInt();
            kiaraFireBallStateHolder.CachedVelocity = Reader.ReadVector2();
            kiaraFireBallStateHolder.IsHitboxActive = Reader.ReadBool();
        }

        protected override void ApplyLoadedState()
        {
            base.ApplyLoadedState();
            // Read from sceneComponentState: on the legacy path this runs before kiaraFireBallStateHolder is reassigned
            if (sceneComponentState is KiaraFireBallStateHolder Loaded) SetHitboxesActive(Loaded.IsHitboxActive);
        }
        #endregion rollback state

        // Legacy holder path. Not used while UsesBinaryState is true; removed when the migration is finished
public override void LoadStateHolder(EHStateHolder ReloadedState)
        {
            base.LoadStateHolder(ReloadedState);
            kiaraFireBallStateHolder = ReloadedState as KiaraFireBallStateHolder;
            if (kiaraFireBallStateHolder == null)
            {
                Debug.LogError("LoadStateHolder() - Invalid KiaraFireballStateHolder");
                return;
            }
        }
    }
}