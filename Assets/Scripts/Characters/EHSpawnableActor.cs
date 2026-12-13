using EmptyHouseGames.ProjectHolo.Managers;

namespace EmptyHouseGames.ProjectHolo.Characters
{
    public class EHSpawnableActor : EHActor
    {
        protected override void AddHitboxComponent()
        {
            // Hitbox Components will be added on spawned and removed on despawn instead...
        }

        public virtual void OnSpawned()
        {
            if (r_IsActive) return;
            r_IsActive = true;
            OnActorEnabled?.Invoke(r_IsActive);
        }

        public virtual void OnDespawned()
        {
            if (!r_IsActive) return;
            r_IsActive = false;
            OnActorEnabled?.Invoke(r_IsActive);
        }

        /// <summary>
        /// Disables a freshly created object so it can sit in the spawn pool. Unlike OnDespawned this does not run any
        /// gameplay cleanup, because the object was never spawned (it has no owner and nothing references it).
        /// </summary>
        public void DeactivateForPool()
        {
            r_IsActive = false;
            OnActorEnabled?.Invoke(false);
        }

        public void DespawnMe()
        {
            EHGameInstance.Instance.SpawnPoolManager.DespawnObject(this);
        }
    }
}