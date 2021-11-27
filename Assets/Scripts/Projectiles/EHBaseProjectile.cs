using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHBaseProjectile : MonoBehaviour, ITickable, ISpawnable
{
    public FHitData ProjectileHitData;

    #region monobehaviour methods
    #endregion monobehaviour methods

    #region override methods
    public void Tick()
    {

    }

    public void OnSpawned()
    {

    }

    public void OnDespawned()
    {

    }

    public MonoBehaviour BaseBehaviour { get { return this; } }
    #endregion override methods

    public virtual void LaunchProjectile()
    {

    }
}
