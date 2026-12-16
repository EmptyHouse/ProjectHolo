using System.Collections.Generic;
using UnityEngine;
using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.GameplayEffects;
using EmptyHouseGames.ProjectHolo.Network;

namespace EmptyHouseGames.ProjectHolo.Managers
{
    struct FEffectData
    {
        public EHEffect Effect;
        // The simulation tick (EHGameState.r_SimulationTick) this effect instance was created on
        public int TickCreated;
    }

    /// <summary>
    /// Our spawnpool manager will be in charge of handling all of our pooled objects in the game
    /// NOTE: We may need to consider situations in which we create objects and have to rollback to a time before it was created
    /// We want to avoid Instantiating and destroying objects during gameplay for both performance and due to issues that we may experience during rollback
    /// </summary>
    public class EHSpawnPoolManager : MonoBehaviour, ISerializable
    {
        /// <summary>
        /// Rollback id, set by EHGameSerializationManager when this is registered (its index in the registration list).
        /// Saved state refers to this object by this id. -1 while not registered.
        /// </summary>
        public int SimId { get; set; } = -1;

        /// <summary>
        /// The instances of one prefab that are waiting to be spawned, oldest first. Saved for rollback as a list of
        /// SimIds, so a replay hands out the same instances in the same order.
        /// </summary>
        private class FreeList<T> where T : class, ISerializable
        {
            public readonly string PrefabName;
            public readonly List<T> Items = new List<T>();

            public FreeList(string PrefabName)
            {
                this.PrefabName = PrefabName;
            }

            public T TakeOldest()
            {
                T Item = Items[0];
                Items.RemoveAt(0);
                return Item;
            }
        }

        // Every pool we have, in the order they were created. The order is the same on every run, so a save needs no names
        private readonly List<FreeList<EHSpawnableActor>> ObjectPools = new List<FreeList<EHSpawnableActor>>();
        private readonly List<FreeList<EHEffect>> EffectPools = new List<FreeList<EHEffect>>();

        // Every effect instance this pool has created, in creation order. Used to destroy effects that were created
        // after the frame we roll back to.
        private readonly List<FEffectData> CreatedEffects = new List<FEffectData>();

        private static FreeList<T> FindPool<T>(List<FreeList<T>> Pools, string PrefabName) where T : class, ISerializable
        {
            foreach (FreeList<T> Pool in Pools)
            {
                if (Pool.PrefabName == PrefabName) return Pool;
            }
            return null;
        }

        private static FreeList<T> FindOrAddPool<T>(List<FreeList<T>> Pools, string PrefabName) where T : class, ISerializable
        {
            FreeList<T> Pool = FindPool(Pools, PrefabName);
            if (Pool == null)
            {
                Pool = new FreeList<T>(PrefabName);
                Pools.Add(Pool);
            }
            return Pool;
        }

        /// <summary>
        /// Creates instances of a spawnable actor ahead of time and puts them in the pool. Do this at match start for
        /// anything that can be spawned during a match: creating objects mid-match is slow and, during a rollback,
        /// they have to be destroyed and created again.
        /// </summary>
        public void PrewarmObject(EHSpawnableActor Prefab, int Count)
        {
            if (Prefab == null) return;
            int AlreadyPooled = FindPool(ObjectPools, Prefab.name)?.Items.Count ?? 0;
            for (int i = AlreadyPooled; i < Count; ++i)
            {
                EHSpawnableActor NewObject = CreateObject(Prefab, null);
                if (NewObject == null) return;
                // Don't use DespawnObject here: it runs OnDespawned, whose cleanup expects the object to have been
                // spawned first (an owner, a target, and so on).
                NewObject.transform.SetParent(transform);
                FindOrAddPool(ObjectPools, Prefab.name).Items.Add(NewObject);
                NewObject.DeactivateForPool();
            }
        }

        /// <summary>
        /// Creates instances of an effect ahead of time and puts them in the pool. See PrewarmObject
        /// </summary>
        public void PrewarmEffect(EHEffect EffectPrefab, int Count)
        {
            if (EffectPrefab == null) return;
            int AlreadyPooled = FindPool(EffectPools, EffectPrefab.name)?.Items.Count ?? 0;
            for (int i = AlreadyPooled; i < Count; ++i)
            {
                EHEffect NewEffect = CreateEffect(EffectPrefab);
                if (NewEffect == null) return;
                DespawnEffect(NewEffect);
            }
        }

        public T SpawnObject<T>(EHSpawnableActor Prefab, FVector2 Position, EHActor Owner = null) where T : EHSpawnableActor
        {
            if (Prefab == null)
            {
                Debug.LogWarning("Prefab was null");
                return null;
            }
            EHSpawnableActor NewObject = GetNextAvailablePooledObject(Prefab, Owner);
            NewObject.transform.SetParent(null);
            // Changing parents makes Unity recalculate the scale, which can round to slightly off 1 if the object is
            // rotated. Set it back to the saved value, or players would differ after one of them rolls back
            NewObject.r_Scale = NewObject.r_Scale;
            NewObject.r_Position = Position;
            NewObject.OnSpawned();
            return (T)NewObject;
        }

        public void DespawnObject(EHSpawnableActor InstanceObj)
        {
            if (InstanceObj == null)
            {
                Debug.LogWarning("Our spawnable object was null");
                return;
            }
            InstanceObj.transform.SetParent(transform);
            FindPool(ObjectPools, InstanceObj.name)?.Items.Add(InstanceObj);
            InstanceObj.OnDespawned();
        }

        private EHSpawnableActor GetNextAvailablePooledObject(EHSpawnableActor Prefab, EHActor Owner)
        {
            FreeList<EHSpawnableActor> Pool = FindPool(ObjectPools, Prefab.name);
            if (Pool != null && Pool.Items.Count > 0)
            {
                EHSpawnableActor SpawnedActor = Pool.TakeOldest();
                SpawnedActor.SetOwner(Owner);
                return SpawnedActor;
            }
            return CreateObject(Prefab, Owner);
        }

        // Creates a new Object with default values
        private EHSpawnableActor CreateObject(EHSpawnableActor Prefab, EHActor Owner)
        {
            FindOrAddPool(ObjectPools, Prefab.name);
            EHSpawnableActor NewObject = EHGameInstance.InstantiateActor<EHSpawnableActor>(Prefab, FVector2.Zero, Owner);
            if (NewObject != null)
            {
                NewObject.transform.position = Vector3.zero;
                NewObject.transform.parent = this.transform;
            }
            else
            {
                Debug.LogWarning("New Object was spawned in an null from Prefab: " + Prefab);
            }
            NewObject.name = Prefab.name;
            return (EHSpawnableActor)NewObject;
        }
    
        private EHEffect CreateEffect(EHEffect EffectPrefab)
        {
            FindOrAddPool(EffectPools, EffectPrefab.name);

            EHEffect NewEffect = Instantiate(EffectPrefab);
            if (NewEffect)
            {
                NewEffect.name = EffectPrefab.name;
                EHLocalGameMode GameMode = EHGameInstance.Instance.GameMode as EHLocalGameMode;
                GameMode.AddSerializable(NewEffect);
                CreatedEffects.Add(new FEffectData()
                {
                    Effect = NewEffect,
                    TickCreated = EHGameInstance.Instance.GameState.r_SimulationTick,
                });
            }
            else
            {
                Debug.LogWarning("Invalid Effect Created");
            }

            return NewEffect;
        }

        private EHEffect GetNextAvailablePoolEffect(EHEffect EffectPrefab)
        {
            FreeList<EHEffect> Pool = FindPool(EffectPools, EffectPrefab.name);
            if (Pool != null && Pool.Items.Count > 0)
            {
                return Pool.TakeOldest();
            }

            return CreateEffect(EffectPrefab);
        }
    
        public T SpawnEffect<T>(T EffectPrefab) where T : EHEffect
        {
            if (!EffectPrefab)
            {
                Debug.LogError("Invalid Effect Prefab Passed In");
                return null;
            }

            EHEffect NewEffect = GetNextAvailablePoolEffect(EffectPrefab);
            return NewEffect as T;
        }

        public void DespawnEffect(EHEffect EffectInstance)
        {
            if (!EffectInstance)
            {
                Debug.LogError("Invalid Effect Trying to be Despawned");
                return;
            }

            FindPool(EffectPools, EffectInstance.name)?.Items.Add(EffectInstance);
        }
    
        public void WriteState(EHStateWriter Writer)
        {
            WritePools(Writer, ObjectPools, "ObjectPools");
            WritePools(Writer, EffectPools, "EffectPools");
        }

        public void ReadState(EHStateReader Reader)
        {
            ReadPools(Reader, ObjectPools);
            ReadPools(Reader, EffectPools);
        }

        private static void WritePools<T>(EHStateWriter Writer, List<FreeList<T>> Pools, string Name) where T : class, ISerializable
        {
            Writer.WriteCount(Pools.Count, Name);
            foreach (FreeList<T> Pool in Pools)
            {
                // Named after the prefab, so a failed rollback test says which pool differs
                Writer.WriteRefList(Pool.Items, Pool.PrefabName);
            }
        }

        private static void ReadPools<T>(EHStateReader Reader, List<FreeList<T>> Pools) where T : class, ISerializable
        {
            int SavedCount = Reader.ReadCount();
            // Pools created after the save. Drop them so a replay that creates them again gets the same order
            if (Pools.Count > SavedCount) Pools.RemoveRange(SavedCount, Pools.Count - SavedCount);
            if (Pools.Count < SavedCount)
            {
                // Pools are only ever removed here, when rolling back to before they existed, so this can't happen
                throw new System.InvalidOperationException($"EHSpawnPoolManager: {SavedCount} pools were saved but only {Pools.Count} exist");
            }
            foreach (FreeList<T> Pool in Pools)
            {
                Reader.ReadRefListInto(Pool.Items);
            }
        }

        /// <summary>
        /// Rollback helper. Destroys effect instances that were created after the given simulation tick. They did not
        /// exist in the state we are rolling back to, so nothing references them anymore.
        /// Pooled actors are destroyed by the game mode (EHLocalGameMode.RemoveObjectsCreatedAfterTick).
        /// </summary>
        public void DestroyEffectsCreatedAfterTick(int Tick)
        {
            for (int i = CreatedEffects.Count - 1; i >= 0; --i)
            {
                if (CreatedEffects[i].TickCreated <= Tick)
                {
                    return;
                }

                if (CreatedEffects[i].Effect != null)
                {
                    Destroy(CreatedEffects[i].Effect);
                }
                CreatedEffects.RemoveAt(i);
            }
        }
    }
}