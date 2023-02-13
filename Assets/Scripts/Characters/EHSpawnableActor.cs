using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHSpawnableActor : EHActor
{
    protected class SpawnableActorState : ActorState
    {
        public bool IsSpawned = false;
        // In the case of normal actors we can assume that they can only have one owner, but in the case of spawnable actors it may change
        public EHActor Owner;
    }

    public bool IsSpawned { get { return CachedSpawnableActorState.IsSpawned; } set { CachedSpawnableActorState.IsSpawned = value; this.gameObject.SetActive(value); } }

    // There are cases where we want our spawnable actor to be tied to an actor owner.
    // for example if we have bullets and they despawn we still want them to know their previous owner in case we need to rollback
    private SpawnableActorState CachedSpawnableActorState;
    #region monobehaviour methods
    protected override void Awake()
    {
        base.Awake();
        CachedSpawnableActorState = (SpawnableActorState)actorState;
        CachedSpawnableActorState.IsSpawned = this.gameObject.activeSelf;
    }
    #endregion monobehaviour methods
    #region override methods
    protected override SceneComponentState InitializeActorStateHolder()
    {
        return new SpawnableActorState();
    }

    public override EHStateHolder SaveStateHolder()
    {
        CachedSpawnableActorState.Owner = GetOwner();
        return base.SaveStateHolder();
    }

    public override void LoadStateHolder(EHStateHolder ReloadedState)
    {
        base.LoadStateHolder(ReloadedState);
        bool PreviousIsSpawned = IsSpawned;
        CachedSpawnableActorState = (SpawnableActorState) ReloadedState;
        SetOwner(CachedSpawnableActorState.Owner);
        if (IsSpawned != PreviousIsSpawned)
        {
            if (IsSpawned)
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
        IsSpawned = true;
    }

    public virtual void OnDespawned()
    {
        IsSpawned = false;
    }
}
