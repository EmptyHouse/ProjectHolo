using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHSpawnableActor : EHActor
{
    protected class SpawnableActorState : ActorState
    {
        public bool IsSpawned = false;
    }

    public bool r_IsSpawned
    {
        get => CachedSpawnableActorState.IsSpawned;
        set
        {
            CachedSpawnableActorState.IsSpawned = value; 
            this.gameObject.SetActive(value);
        } 
    }

    // There are cases where we want our spawnable actor to be tied to an actor owner.
    // for example if we have bullets and they despawn we still want them to know their previous owner in case we need to rollback
    private SpawnableActorState CachedSpawnableActorState;
    #region monobehaviour methods
    protected override void Awake()
    {
        base.Awake();
        CachedSpawnableActorState = (SpawnableActorState)actorState;
        CachedSpawnableActorState.IsSpawned = gameObject.activeSelf;
    }
    #endregion monobehaviour methods
    #region override methods
    protected override SceneComponentState InitializeActorStateHolder()
    {
        return new SpawnableActorState();
    }

    public override void LoadStateHolder(EHStateHolder ReloadedState)
    {
        base.LoadStateHolder(ReloadedState);
        bool PreviousIsSpawned = r_IsSpawned;
        CachedSpawnableActorState = (SpawnableActorState) ReloadedState;
        SetOwner(CachedSpawnableActorState.Owner);
        if (r_IsSpawned != PreviousIsSpawned)
        {
            if (r_IsSpawned)
            {
                EHGameInstance.Instance.SpawnPoolManager.RemoveFromSpawnpool(this);
            }
            else
            {
                EHGameInstance.Instance.SpawnPoolManager.DespawnObject(this);
            }
        }
    }
    #endregion override methods

    public virtual void OnSpawned()
    {
        r_IsSpawned = true;
    }

    public virtual void OnDespawned()
    {
        r_IsSpawned = false;
    }

    public void DespawnMe()
    {
        EHGameInstance.Instance.SpawnPoolManager.DespawnObject(this);
    }
}
