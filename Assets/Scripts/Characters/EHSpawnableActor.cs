using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHSpawnableActor : EHBaseActor
{
    public class SpawnableActorState : ActorState
    {
        public bool IsSpawned = false;
    }

    #region override methods
    public override ActorState InitializeActorStateHolder()
    {
        return new SpawnableActorState();
    }
    #endregion override methods

    public virtual void OnSpawned()
    {
        ((SpawnableActorState)actorState).IsSpawned = true;
    }

    public virtual void OnDespawned()
    {
        ((SpawnableActorState)actorState).IsSpawned = false;
    }
}
