using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class EHTime
{
    public const int DesiredFrameRate = 60;
    public static float TimeScale { 
        get
        {
            return CachedTimeScale;
        }
        set
        {
            CachedTimeScale = value;
            CachedDeltaTime = CachedTimeScale * FixedDeltaTime;
        } }
    public static float DeltaTime { get { return CachedDeltaTime; } }
    private const float FixedDeltaTime = 1f / DesiredFrameRate;
    private static float CachedTimeScale = 1;
    private static float CachedDeltaTime = CachedTimeScale * FixedDeltaTime;

}
