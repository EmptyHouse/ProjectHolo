using System.Collections.Generic;
using UnityEngine;
using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.Collections;
using EmptyHouseGames.ProjectHolo.GameplayEffects;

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

        private class SpawnPoolStateHolder : EHStateHolder
        {
            public Dictionary<string, EHQueue<EHSpawnableActor>> SpawnPoolDictionary;
            public Dictionary<string, EHQueue<EHEffect>> SpawnPoolEffectDictionary;
        }

        private SpawnPoolStateHolder spawnPoolStateHolder;

        private Dictionary<string, EHQueue<EHSpawnableActor>> r_SpawnPoolDictionary =
            new Dictionary<string, EHQueue<EHSpawnableActor>>();

        private Dictionary<string, EHQueue<EHEffect>> r_SpawnPoolEffectDictionary =
            new Dictionary<string, EHQueue<EHEffect>>();
    
        // Every effect instance this pool has created, in creation order. Used to destroy effects that were created
        // after the frame we roll back to.
        private readonly List<FEffectData> CreatedEffects = new List<FEffectData>();

        public void InitializeSpawnPool()
        {
            spawnPoolStateHolder = new SpawnPoolStateHolder
            {
                SpawnPoolDictionary = new Dictionary<string, EHQueue<EHSpawnableActor>>(),
                SpawnPoolEffectDictionary = new Dictionary<string, EHQueue<EHEffect>>()
            };
        }

        /// <summary>
        /// Creates instances of a spawnable actor ahead of time and puts them in the pool. Do this at match start for
        /// anything that can be spawned during a match: creating objects mid-match is slow and, during a rollback,
        /// they have to be destroyed and created again.
        /// </summary>
        public void PrewarmObject(EHSpawnableActor Prefab, int Count)
        {
            if (Prefab == null) return;
            r_SpawnPoolDictionary.TryGetValue(Prefab.name, out EHQueue<EHSpawnableActor> ExistingQueue);
            int AlreadyPooled = ExistingQueue?.Size ?? 0;
            for (int i = AlreadyPooled; i < Count; ++i)
            {
                EHSpawnableActor NewObject = CreateObject(Prefab, null);
                if (NewObject == null) return;
                // Don't use DespawnObject here: it runs OnDespawned, whose cleanup expects the object to have been
                // spawned first (an owner, a target, and so on).
                NewObject.transform.SetParent(transform);
                r_SpawnPoolDictionary[Prefab.name].Enqueue(NewObject);
                NewObject.DeactivateForPool();
            }
        }

        /// <summary>
        /// Creates instances of an effect ahead of time and puts them in the pool. See PrewarmObject
        /// </summary>
        public void PrewarmEffect(EHEffect EffectPrefab, int Count)
        {
            if (EffectPrefab == null) return;
            r_SpawnPoolEffectDictionary.TryGetValue(EffectPrefab.name, out EHQueue<EHEffect> ExistingQueue);
            int AlreadyPooled = ExistingQueue?.Size ?? 0;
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
            if (r_SpawnPoolDictionary.TryGetValue(InstanceObj.name, out EHQueue<EHSpawnableActor> SpawnQueue))
            {
                SpawnQueue.Enqueue(InstanceObj);
            }
            InstanceObj.OnDespawned();
        }

        private EHSpawnableActor GetNextAvailablePooledObject(EHSpawnableActor Prefab, EHActor Owner)
        {
            if (r_SpawnPoolDictionary.TryGetValue(Prefab.name, out EHQueue<EHSpawnableActor> SpawnQueue))
            {
                if (SpawnQueue.Size > 0)
                {
                    EHSpawnableActor SpawnedActor = SpawnQueue.Dequeue();
                    SpawnedActor.SetOwner(Owner);
                    return SpawnedActor;
                }
            }
            return CreateObject(Prefab, Owner);
        }

        // Creates a new Object with default values
        private EHSpawnableActor CreateObject(EHSpawnableActor Prefab, EHActor Owner)
        {
            if (!r_SpawnPoolDictionary.ContainsKey(Prefab.name))
            {
                r_SpawnPoolDictionary.Add(Prefab.name, new EHQueue<EHSpawnableActor>());
            }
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
            if (!r_SpawnPoolEffectDictionary.ContainsKey(EffectPrefab.name))
            {
                r_SpawnPoolEffectDictionary.Add(EffectPrefab.name, new EHQueue<EHEffect>());
            }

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
            if (r_SpawnPoolEffectDictionary.TryGetValue(EffectPrefab.name, out EHQueue<EHEffect> EffectQueue))
            {
                if (EffectQueue.Size > 0)
                {
                    return EffectQueue.Dequeue();
                }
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

            if (r_SpawnPoolEffectDictionary.TryGetValue(EffectInstance.name, out EHQueue<EHEffect> EffectQueue))
            {
                EffectQueue.Enqueue(EffectInstance);
            }
        }
    
        public EHStateHolder SaveStateHolder()
        {
            Dictionary<string, EHQueue<EHSpawnableActor>> SpawnPoolDictionaryCopy = new Dictionary<string, EHQueue<EHSpawnableActor>>();
            Dictionary<string, EHQueue<EHEffect>> SpawnPoolEffectCopy = new Dictionary<string, EHQueue<EHEffect>>();
            foreach (var SpawnPoolKeyValue in r_SpawnPoolDictionary)
            {
                SpawnPoolDictionaryCopy.Add(SpawnPoolKeyValue.Key, SpawnPoolKeyValue.Value.Copy());
            }

            foreach (var SpawnPoolKeyValue in r_SpawnPoolEffectDictionary)
            {
                SpawnPoolEffectCopy.Add(SpawnPoolKeyValue.Key, SpawnPoolKeyValue.Value.Copy());
            }

            spawnPoolStateHolder.SpawnPoolDictionary = SpawnPoolDictionaryCopy;
            spawnPoolStateHolder.SpawnPoolEffectDictionary = SpawnPoolEffectCopy;
            return spawnPoolStateHolder;
        }

        public void LoadStateHolder(EHStateHolder ReloadState)
        {
            spawnPoolStateHolder = ReloadState as SpawnPoolStateHolder;
            // Copy the queues so that spawning/despawning never changes the saved state we loaded from
            r_SpawnPoolDictionary = new Dictionary<string, EHQueue<EHSpawnableActor>>();
            foreach (var SpawnPoolKeyValue in spawnPoolStateHolder.SpawnPoolDictionary)
            {
                r_SpawnPoolDictionary.Add(SpawnPoolKeyValue.Key, SpawnPoolKeyValue.Value.Copy());
            }

            r_SpawnPoolEffectDictionary = new Dictionary<string, EHQueue<EHEffect>>();
            foreach (var SpawnPoolKeyValue in spawnPoolStateHolder.SpawnPoolEffectDictionary)
            {
                r_SpawnPoolEffectDictionary.Add(SpawnPoolKeyValue.Key, SpawnPoolKeyValue.Value.Copy());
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