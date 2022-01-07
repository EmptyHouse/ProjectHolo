using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHSpawnableActor : EHBaseActor
{
    protected class SpawnableActorState : ActorState
    {
        public EHBaseActor OwningActor = null;
        public bool IsSpawned = false;
    }

    public bool IsSpawned { get { return CachedSpawnableActorState.IsSpawned; } set { CachedSpawnableActorState.IsSpawned = value; this.gameObject.SetActive(value); } }

    // There are cases where we want our spawnable actor to be tied to an actor owner.
    // for example if we have bullets and they despawn we still want them to know their previous owner in case we need to rollback
    public EHBaseActor OwningActor { get { return CachedSpawnableActorState.OwningActor; } set { CachedSpawnableActorState.OwningActor = value; } }
    private SpawnableActorState CachedSpawnableActorState;

    public void SetSpawnableActorOwner(EHBaseActor OwningActor)
    {
        this.OwningActor = OwningActor;
    }

    #region override methods
    protected override ActorState InitializeActorStateHolder()
    {
        CachedSpawnableActorState = new SpawnableActorState();
        return CachedSpawnableActorState;
    }

    public override void LoadStateHolder(EHStateHolder ReloadedState)
    {
        base.LoadStateHolder(ReloadedState);
        CachedSpawnableActorState = (SpawnableActorState)ReloadedState;
        if (IsSpawned != CachedSpawnableActorState.IsSpawned)
        {
            IsSpawned = CachedSpawnableActorState.IsSpawned;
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
