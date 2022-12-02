using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;


public class EHPlayerState : MonoBehaviour
{
    #region events
    public UnityAction OnMeterUpdated;
    #endregion events
    
    public const int MaxMeterBars = 4;
    public const int MeterIncrements = 100;
    public int TotalMeter { get; set; }

    public void IncrementMeter(int MeterToAdd)
    {
        TotalMeter = Mathf.Clamp(TotalMeter + MeterToAdd, 0, MaxMeterBars * MeterIncrements);
        OnMeterUpdated?.Invoke();
    }

    public bool AttemptUseMeter(int RequiredBars)
    {
        if (RequiredBars <= 0) return false;

        if ((TotalMeter / MeterIncrements) >= RequiredBars)
        {
            TotalMeter -= (RequiredBars * MeterIncrements);
            OnMeterUpdated?.Invoke();
            return true;
        }

        return false;
    }
}
