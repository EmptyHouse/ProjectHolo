using System;
using System.Collections;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo;
using UnityEngine;

public class EHGameWorld : MonoBehaviour
{
    public float MinBounds => -BoundsSize;
    public float MaxBounds => BoundsSize;
    public EHSpawnPoint[] CharacterSpawnPoints;
    public EHCameraSpawnPoint CameraSpawnPoint;
    public float BoundsSize = 10;
    
    #region monobehaviour methods

    public void Start()
    {
        if (EHGameInstance.Instance.GameMode)
        {
            EHGameInstance.Instance.GameMode.OnBackgroundWorldReady();
        }
        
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
