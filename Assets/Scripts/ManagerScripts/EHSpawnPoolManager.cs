using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using EmptyHouseGames.ProjectHolo;


/// <summary>
/// Our spawnpool manager will be in charge of handling all of our pooled objects in the game
/// NOTE: We may need to consider situations in which we create objects and have to rollback to a time before it was created
/// </summary>
public class EHSpawnPoolManager : MonoBehaviour
{
    private Dictionary<string, Queue<ISpawnable>> SpawnPoolDictionary = new Dictionary<string, Queue<ISpawnable>>();

    public void InitializePooledObjects(ISpawnable Prefab, byte InitialSpawnCount = 3)
    {
        int CurrentCount = 0;
        if (SpawnPoolDictionary.TryGetValue(Prefab.BaseBehaviour.name, out Queue<ISpawnable> SpawnQueue))
        {
            CurrentCount = SpawnQueue.Count;
        }
        for (int i = 0; i < InitialSpawnCount - CurrentCount; ++i)
        {
            DespawnObject(CreateObject(Prefab));
        }
    }

    public ISpawnable SpawnObject(ISpawnable Prefab, FVector2 Position)
    {
        if (Prefab == null)
        {
            Debug.LogWarning("Prefab was null");
            return null;
        }
        ISpawnable NewObject = GetNextAvailablePooledObject(Prefab);
        NewObject.OnSpawned();
        return NewObject;
    }

    public void DespawnObject(ISpawnable InstanceObj)
    {
        if (InstanceObj == null)
        {
            Debug.LogWarning("Our spawnable object was null");
            return;
        }
        InstanceObj.BaseBehaviour.gameObject.SetActive(false);
        if (SpawnPoolDictionary.TryGetValue(InstanceObj.BaseBehaviour.name, out Queue<ISpawnable> SpawnQueue))
        {
            SpawnQueue.Enqueue(InstanceObj);
        }
        InstanceObj.OnDespawned();
    }

    private ISpawnable GetNextAvailablePooledObject(ISpawnable Prefab)
    {
        MonoBehaviour PrefabMonoBehaviour = Prefab.BaseBehaviour;
        if (SpawnPoolDictionary.TryGetValue(PrefabMonoBehaviour.name, out Queue<ISpawnable> SpawnQueue))
        {
            if (SpawnQueue.Count > 0)
            {
                return SpawnQueue.Dequeue();
            }
        }
        return CreateObject(Prefab);
    }

    // Creates a new Object with default values
    private ISpawnable CreateObject(ISpawnable Prefab)
    {
        MonoBehaviour NewObject = Instantiate(Prefab.BaseBehaviour);
        if (NewObject != null)
        {
            NewObject.transform.position = Vector3.zero;
            NewObject.gameObject.SetActive(false);
            NewObject.transform.parent = this.transform;
        }
        else
        {
            Debug.LogWarning("New Object was spawned in an null from Prefab: " + Prefab);
        }
        NewObject.name = Prefab.BaseBehaviour.name;
        return (ISpawnable)NewObject;
    }
}
