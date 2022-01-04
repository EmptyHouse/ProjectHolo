using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHProjectileLaunchComponent : EHBaseActorComponent
{
    [Tooltip("All valid projectiles that the character launch"), SerializeField]
    private EHBaseProjectile[] ValidProjectilePrefabs = new EHBaseProjectile[1];


    #region monobehaviour methods
    protected override void Awake()
    {
        base.Awake();
    }
    #endregion monobehaivour methods
    public void LaunchProjectile(int ProjectileIndex = 0)
    {
        
    }


    // Set up all projectiles to be spawnpooled
    private void InitializeProjectiles()
    {

    }
}
