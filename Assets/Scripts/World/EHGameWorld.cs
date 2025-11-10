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

