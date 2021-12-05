using System.Collections;
using System.Collections.Generic;
using System;
using UnityEngine;
using EmptyHouseGames.ProjectHolo;

public static class EHRandom
{
    private static System.Random Rand;
    private static Queue<int> CachedGeneratedIntValues;
    private static bool WasRestored;

    public static void InitializeRandom(int Seed)
    {
        Rand = new System.Random(Seed);
        CachedGeneratedIntValues = new Queue<int>();
        WasRestored = false;
    }

    public static void RestoreRandom(int Count)
    {
        for (int i = 0; i < Count; ++i)
        {
            CachedGeneratedIntValues.Dequeue();
        }
        WasRestored = true;
    }

    public static float NextFloat()
    {
        return (float)GenerateInt() / (float)(int.MaxValue - 1);
    }

    public static int Next()
    {
        return GenerateInt();
    }
    
    // Returns a value between 0 and Max (exclusive)
    public static int Next(int Max)
    {
        return GenerateInt() % Max;
    }

    // Returns a vale between Min (inclusive) and Max (exclusive)
    public static int Next(int Min, int Max)
    {
        return (GenerateInt() % (Max - Min)) + Min;
    }

    // Returns a random unit Vector 
    public static FVector2 GetRandomUnitVector()
    {
        float Radians = 2f * NextFloat();
        return new FVector2(Mathf.Cos(Radians), Mathf.Sin(Radians));
    }

    private static int GenerateInt()
    {
        if (WasRestored)
        {
            if (CachedGeneratedIntValues.Count > 0)
            {
                return CachedGeneratedIntValues.Dequeue();
            }
            WasRestored = false;
        }
        int RandVal = Rand.Next();
        CachedGeneratedIntValues.Enqueue(RandVal);
        return RandVal;
    }
}
