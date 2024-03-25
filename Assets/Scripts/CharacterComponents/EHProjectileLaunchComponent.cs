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
                    X = Mathf.Sign(transform.localScale.x) * LaunchPoint.right.x,
                    Y = Mathf.Sign(transform.localScale.x) * LaunchPoint.right.y,
                };
                
                // In some cases we want projectiles to spawn within the bounds of the world. This will do a check to ensure they are within the world bounds along the x
                if (ValidProjectilePrefabs[ProjectileIndex].GetSpawnWithinBounds())
                {
                    EHLocalGameMode LocalGameMode = (EHLocalGameMode) EHGameInstance.Instance.GameMode;
                    float MinX = LocalGameMode.GameWorldSettings.MinBounds;
                    float MaxX = LocalGameMode.GameWorldSettings.MaxBounds;
                    SpawnPosition.X = Mathf.Max(MinX, Mathf.Min(MaxX, SpawnPosition.X));
                }
                EHBaseProjectile projectile = AssociatedActor.SpawnActor(ValidProjectilePrefabs[ProjectileIndex], SpawnPosition);
                projectile.SetOwner(AssociatedActor);
                projectile.SetOwningActor(AssociatedActor);
                projectile.OnLaunchProjectile(LaunchDirection);
            }
        }
    }


    // Set up all projectiles to be spawnpooled
    private void InitializeProjectiles()
    {

    }
}
