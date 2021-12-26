using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHBaseProjectile : EHBaseActor, ITickable, ISpawnable
{
    public FHitData ProjectileHitData;

    #region monobehaviour methods
    #endregion monobehaviour methods

    #region override methods
    public override void Tick()
    {

    }

    public void OnSpawned()
    {

    }

    public void OnDespawned()
    {

    }
    #endregion override methods

    public virtual void LaunchProjectile()
    {

    }
}
