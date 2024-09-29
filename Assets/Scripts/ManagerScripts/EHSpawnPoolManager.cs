using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using EmptyHouseGames.ProjectHolo;
using EmptyHouseGames.ProjectHolo.Collections;


/// <summary>
/// Our spawnpool manager will be in charge of handling all of our pooled objects in the game
/// NOTE: We may need to consider situations in which we create objects and have to rollback to a time before it was created
/// We want to avoid Instantiating and destroying objects during gameplay for both performance and due to issues that we may experience during rollback
/// </summary>
public class EHSpawnPoolManager : MonoBehaviour
{
    private Dictionary<string, EHQueue<EHSpawnableActor>> SpawnPoolDictionary = new Dictionary<string, EHQueue<EHSpawnableActor>>();

    // public void InitializePooledObjects(EHSpawnableActor Prefab, byte InitialSpawnCount = 3)
    // {
    //     int CurrentCount = 0;
    //     if (SpawnPoolDictionary.TryGetValue(Prefab.name, out EHQueue<EHSpawnableActor> SpawnQueue))
    //     {
    //         CurrentCount = SpawnQueue.Size;
    //     }
    //     for (int i = 0; i < InitialSpawnCount - CurrentCount; ++i)
    //     {
    //         CreateObject(Prefab).IsSpawned = false;
    //     }
    // }

    public T SpawnObject<T>(EHSpawnableActor Prefab, FVector2 Position, EHActor Owner = null) where T : EHSpawnableActor
    {
        if (Prefab == null)
        {
            Debug.LogWarning("Prefab was null");
            return null;
        }
        EHSpawnableActor NewObject = GetNextAvailablePooledObject(Prefab, Owner);
        NewObject.r_IsSpawned = true;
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
        InstanceObj.r_IsSpawned = false;
        InstanceObj.transform.SetParent(transform);
        if (SpawnPoolDictionary.TryGetValue(InstanceObj.name, out EHQueue<EHSpawnableActor> SpawnQueue))
        {
            SpawnQueue.Enqueue(InstanceObj);
        }
        InstanceObj.OnDespawned();
    }

    private EHSpawnableActor GetNextAvailablePooledObject(EHSpawnableActor Prefab, EHActor Owner)
    {
        if (SpawnPoolDictionary.TryGetValue(Prefab.name, out EHQueue<EHSpawnableActor> SpawnQueue))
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
        if (!SpawnPoolDictionary.ContainsKey(Prefab.name))
        {
            SpawnPoolDictionary.Add(Prefab.name, new EHQueue<EHSpawnableActor>());
        }
        EHSpawnableActor NewObject = EHGameInstance.InstantiateActor<EHSpawnableActor>(Prefab, FVector2.Zero, Owner);
        if (NewObject != null)
        {
            NewObject.transform.position = Vector3.zero;
            NewObject.r_IsSpawned = false;
            NewObject.transform.parent = this.transform;
        }
        else
        {
            Debug.LogWarning("New Object was spawned in an null from Prefab: " + Prefab);
        }
        NewObject.name = Prefab.name;
        return (EHSpawnableActor)NewObject;
    }

    // Adds a spawnable actor from the spawnpool without calling spawn events. You can use this when spawnable actors are rolled back
    public void AddToSpawnPool(EHSpawnableActor SpawnableActor)
    {
        if (SpawnPoolDictionary.TryGetValue(SpawnableActor.name, out EHQueue<EHSpawnableActor> SpawnQueue))
        {
            SpawnQueue.Enqueue(SpawnableActor);
        }
    }

    // Removes a spawnable actor from the spawn pool without calling despawn events. This is primarily used for rollback
    public void RemoveFromSpawnpool(EHSpawnableActor SpawnableActor)
    {
        if (SpawnPoolDictionary.TryGetValue(SpawnableActor.name, out EHQueue<EHSpawnableActor> SpawnQueue))
        {
            SpawnQueue.RemoveElement(SpawnableActor);
        }
    }
}
