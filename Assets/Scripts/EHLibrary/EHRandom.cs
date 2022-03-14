using System.Collections;
using System.Collections.Generic;
using System;
using UnityEngine;
using EmptyHouseGames.ProjectHolo;


/// <summary>
/// Random number generator that is also able to be rolled back. By resetting the seed to a previous value, we can reset the
/// order of randomly generated numbers
/// </summary>
public class EHRandom : ISerializable
{
    private float CurrentSeed;
    private const float ScalerMultiply = 1.57f;
    private const float ScalerAdd = 10150;

    private void SetCurrentSeed(float SeedValue)
    {
        
    }
    
    // Returns our current seed for rollback purposes. We will want to restore this value
    private float GetCurrentSeed()
    {
        return CurrentSeed;
    }

    public static float RandomFloat()
    {
        return 0;
    }

    public static int RandomRange(int min, int max)
    {
        return 0;
    }

    public static float RandomRange(float min, float max)
    {
        return 0;
    }
    
    #region override methods
    public EHStateHolder SaveStateHolder()
    {
        throw new NotImplementedException();
    }

    public void LoadStateHolder(EHStateHolder ReloadState)
    {
        throw new NotImplementedException();
    }
    #endregion override methods
}
