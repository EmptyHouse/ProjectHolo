using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using EmptyHouseGames.ProjectHolo;

[RequireComponent(typeof(EHPhysics2D))]
public class EHBaseProjectile : EHSpawnableActor
{
    [System.Serializable]
    protected class ProjectileState : ActorState
    {
    }

    public FHitData ProjectileHitData;
    public float LaunchSpeed;
    protected EHPhysics2D CachedPhysics;
    protected EHPlayableCharacter OwningCharacter;

    #region monobehaviour methods
    protected override void Awake()
    {
        base.Awake();
        CachedPhysics = GetComponent<EHPhysics2D>();
    }

    protected virtual void OnValidate()
    {

    }
    #endregion monobehaviour methods

    #region override methods
    public override void OnSpawned()
    {

    }

    public override void OnDespawned()
    {
        OwningCharacter = null;
    }
    #endregion override methods
    // 
    public virtual void OnLaunchProjectile(FVector2 LauchDirection)
    {
        CachedPhysics.Velocity = LauchDirection * LaunchSpeed;
    }

    public void SetOwningCharacter(EHPlayableCharacter OwningCharacter)
    {
        this.OwningCharacter = OwningCharacter;
    }
}
