using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHActor : MonoBehaviour
{
    public const float UnityUnitConversion = 100000f;
    public Vector2Int Position
    {
        get { return CachedPosition; }
        set 
        { 
            CachedPosition = value; 
            transform.position = new Vector3(value.x, value.y, 0) / UnityUnitConversion; 
        }
    }
    private Vector2Int CachedPosition;
}
