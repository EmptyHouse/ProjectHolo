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
    /// <summary>
    /// Rollback id, set by EHGameSerializationManager when this is registered (its index in the registration list).
    /// Saved state refers to this object by this id. -1 while not registered.
    /// </summary>
    public int SimId { get; set; } = -1;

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

    /// <summary>
    /// Rollback-safe random number in [Min, Max]: the same Seed always gives the same value, so there is no state to
    /// save. Build the seed from simulation values (frame number, an effect's FramesPassed...) and never from time.
    /// Use a different seed for each value you need in the same frame (e.g. Frame * 2 and Frame * 2 + 1).
    /// </summary>
    public static float HashRange(int Seed, float Min, float Max)
    {
        // lowbias32 integer hash
        uint Hash = unchecked((uint)Seed * 0x9E3779B9u);
        Hash ^= Hash >> 16;
        Hash = unchecked(Hash * 0x7FEB352Du);
        Hash ^= Hash >> 15;
        Hash = unchecked(Hash * 0x846CA68Bu);
        Hash ^= Hash >> 16;
        return Min + (Hash / (float)uint.MaxValue) * (Max - Min);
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
