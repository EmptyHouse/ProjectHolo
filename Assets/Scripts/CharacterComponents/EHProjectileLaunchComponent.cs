using UnityEngine;
using EmptyHouseGames.ProjectHolo.Projectiles;

namespace EmptyHouseGames.ProjectHolo.CharacterComponent
{
    public class EHProjectileLaunchComponent : EHActorComponent
    {
        [Tooltip("Transforms that will drive the launch position and angle of our projectiles")]
        public Transform[] LaunchPointTransforms;
        [Tooltip("All valid projectiles that the character launch"), SerializeField]
        private EHBaseProjectile[] ValidProjectilePrefabs = new EHBaseProjectile[1];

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
                
                    EHBaseProjectile projectile = AssociatedActor.SpawnActor(ValidProjectilePrefabs[ProjectileIndex], SpawnPosition);
                    projectile.OnLaunchProjectile(LaunchDirection);
                }
            }
        }
    }
}

