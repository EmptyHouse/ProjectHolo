using UnityEngine;

using EmptyHouseGames.ProjectHolo.CharacterComponent;
using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.Hitbox;
using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.Physics;

namespace EmptyHouseGames.ProjectHolo.Projectiles
{
    [RequireComponent (typeof(EHPhysics2D))]
    [RequireComponent (typeof(EHAttackComponent))]
    public class EHBaseProjectile : EHSpawnableActor
    {
        private readonly int Anim_HitConfirm = Animator.StringToHash("HitConfirm");

        protected EHPhysics2D CachedPhysics;
        protected EHAttackComponent CachedAttackComponent;
        private EHHitboxComponent HitboxComponent;
    
        [SerializeField] protected float LaunchSpeed = 5f;
        [SerializeField] private bool SetDirectionOfOwner = false;
        [SerializeField] protected float DespawnBounds = 1;
        [SerializeField] protected bool TriggerOnHitConfirm;
        [SerializeField] protected bool SpawnWithinWorldBounds;

        #region monobehaviour methods
        protected override void Awake()
        {
            base.Awake();
            CachedPhysics = GetComponent<EHPhysics2D>();
            CachedAttackComponent = GetComponent<EHAttackComponent>();
            HitboxComponent = GetComponent<EHHitboxComponent>();
            CachedAttackComponent.r_OnAttackEvent += OnProjectileHitTarget;
            if (EHGameInstance.Instance.GameState)
            {
                EHGameInstance.Instance.GameState.OnResetRound += OnRoundReset;
            }
        }
    
        #endregion monobehaviour methods

        #region override methods

        public override void OnSpawned()
        {
            base.OnSpawned();
            if (SpawnWithinWorldBounds)
            {
                EHLocalGameMode LocalGameMode = (EHLocalGameMode) EHGameInstance.Instance.GameMode;
                float MinX = LocalGameMode.GameWorldSettings.MinBounds;
                float MaxX = LocalGameMode.GameWorldSettings.MaxBounds;
                float X = Mathf.Max(MinX, Mathf.Min(MaxX, r_Position.X));
                r_Position = new FVector2(X, r_Position.Y);
            }
            if (SetDirectionOfOwner && GetOwner())
            {
                r_Scale = new FVector2(Mathf.Sign(GetOwner().r_Scale.X), r_Scale.Y);
            }

            EHGameInstance.Instance.HitboxManager.AddHitboxComponent(HitboxComponent);
        }

        public override void OnDespawned()
        {
            SetOwner(null);
            EHGameInstance.Instance.HitboxManager.RemoveHitboxComponent(HitboxComponent);
            base.OnDespawned();
        }

        // If the state holder is null remember to set it to its default state instead
        #endregion override methods
        private void OnProjectileHitTarget()
        {
            if (TriggerOnHitConfirm)
            {
                if (GetOwner() is EHPlayableCharacter PlayableCharacter)
                {
                    PlayableCharacter.ActorStateMachine.SetTrigger(Anim_HitConfirm);
                }
            }
        }

        // 
        public virtual void OnLaunchProjectile(FVector2 LaunchDirection)
        {
            CachedPhysics.r_Velocity = LaunchDirection * LaunchSpeed;
        
        }

        public bool GetSpawnWithinBounds() => SpawnWithinWorldBounds;

        public void OnBeginDespawnProjectile()
        {
            EHGameInstance.Instance.SpawnPoolManager.DespawnObject(this);
        }
    

        protected virtual void OnRoundReset()
        {
            if (!r_IsActive) return;
        
            OnBeginDespawnProjectile();
        }

        protected bool CheckOutsideWorldBounds()
        {
            EHLocalGameMode GameMode = GetGameMode<EHLocalGameMode>();
            if (!GameMode)
            {
                Debug.LogWarning("Invalid GameMode");
                return false;
            }

            float MaxX = GameMode.GameWorldSettings.MaxBounds;
            float MinX = GameMode.GameWorldSettings.MinBounds;
            return r_Position.X > MaxX + DespawnBounds || r_Position.X < MinX - DespawnBounds;
        }
    }
}