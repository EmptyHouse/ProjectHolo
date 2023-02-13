using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using EmptyHouseGames.ProjectHolo;

public class EHProjectileLaunchComponent : EHActorComponent
{
    [Tooltip("Transforms that will drive the launch position and angle of our projectiles")]
    public Transform[] LaunchPointTransforms;
    [Tooltip("All valid projectiles that the character launch"), SerializeField]
    private EHBaseProjectile[] ValidProjectilePrefabs = new EHBaseProjectile[1];


    #region monobehaviour methods
    protected override void Awake()
    {
        base.Awake();
    }
    #endregion monobehaivour methods
    public void OnLaunchProjectile(int ProjectileIndex = 0)
    {
        if (ProjectileIndex < 0 || ProjectileIndex >= ValidProjectilePrefabs.Length)
        {
            Debug.LogWarning("Invalid Projectile Index");
            return;
        }
        foreach (Transform LaunchPoint in LaunchPointTransforms)
        {
            if (LaunchPoint.gameObject.activeSelf)
            {
                FVector2 SpawnPosition = new FVector2()
                {
                    X = LaunchPoint.position.x,
                    Y = LaunchPoint.position.y,
                };
                FVector2 LaunchDirection = new FVector2()
                {
                    X = Mathf.Sign(this.transform.localScale.x) * LaunchPoint.right.x,
                    Y = Mathf.Sign(transform.localScale.x) * LaunchPoint.right.y,
                };
                EHBaseProjectile projectile = EHGameInstance.Instance.SpawnPoolManager.SpawnObject<EHBaseProjectile>(ValidProjectilePrefabs[ProjectileIndex], SpawnPosition);
                projectile.SetOwningActor(AssociatedActor);
                projectile.transform.right =  LaunchDirection;
                projectile.OnLaunchProjectile(LaunchDirection);
            }
        }
    }


    // Set up all projectiles to be spawnpooled
    private void InitializeProjectiles()
    {

    }
}
