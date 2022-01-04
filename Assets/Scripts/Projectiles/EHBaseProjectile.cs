using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHBaseProjectile : EHSpawnableActor
{
    public class ProjectileState : ActorState
    {
    }

    public FHitData ProjectileHitData;

    #region monobehaviour methods
    #endregion monobehaviour methods

    #region override methods
    public override void OnSpawned()
    {

    }

    public override void OnDespawned()
    {

    }
    #endregion override methods

    public virtual void LaunchProjectile()
    {

    }
}
