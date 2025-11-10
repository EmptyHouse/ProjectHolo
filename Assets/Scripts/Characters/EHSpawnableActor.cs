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

        public void DespawnMe()
        {
            EHGameInstance.Instance.SpawnPoolManager.DespawnObject(this);
        }
    }
}