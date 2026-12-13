using System;
using EmptyHouseGames.ProjectHolo.Managers;
using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.World
{
    [Serializable]
    public struct FSpawnPointData
    {
        public EHSpawnPoint[] CharacterSpawnPoints;
        public EHCameraSpawnPoint CameraSpawnPoint;
    }
    
    public enum ESpawnRegion
    {
        Center,
        Left,
        Right,
    }
    
    public class EHGameWorld : MonoBehaviour
    {
        public float MinBounds => -BoundsSize;
        public float MaxBounds => BoundsSize;
        public FSpawnPointData[] SpawnRegionData;
        public float BoundsSize = 10;
        [Tooltip("How far inside MinBounds/MaxBounds a character's position (its root X) stops at the walls. " +
                 "The wall limit uses the position, not the collider, so every character reaches the same edge")]
        public float WallMargin = 0f;
        public float MinCharacterX => MinBounds + WallMargin;
        public float MaxCharacterX => MaxBounds - WallMargin;

        #region monobehaviour methods
    
        public void Start()
        {
            if (EHGameInstance.Instance.GameMode)
            {
                EHGameInstance.Instance.GameMode.OnBackgroundWorldReady();
            }
            
        }
    
        public FSpawnPointData GetSpawnPointDataByRegion(ESpawnRegion SpawnRegion = ESpawnRegion.Center, bool IsFlipped = false)
        {
            int SpawnRegionIndex = (int) SpawnRegion;
            FSpawnPointData SpawnData = SpawnRegionData[SpawnRegionIndex];
            if (IsFlipped)
            {
                SpawnData.CharacterSpawnPoints = new EHSpawnPoint[]
                {
                    SpawnData.CharacterSpawnPoints[1],
                    SpawnData.CharacterSpawnPoints[0]
                };
            }
            return SpawnData;
        }
    
        private void OnDrawGizmos()
        {
            EHDebug.DrawLine(FVector2.Left * BoundsSize, FVector2.Right * BoundsSize);
            FVector2 OriginPoint = FVector2.Left * BoundsSize;
            EHDebug.DrawLine(OriginPoint, OriginPoint + FVector2.Up * 5);
            OriginPoint = FVector2.Right * BoundsSize;
            EHDebug.DrawLine(OriginPoint, OriginPoint + FVector2.Up * 5);
        }
        #endregion monobehaviour methods
    }
}

