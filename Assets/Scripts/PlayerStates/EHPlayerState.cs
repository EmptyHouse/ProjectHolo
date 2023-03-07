using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public struct FComboData
{
    public int ComboCount;
    public int ComboDamage;
}
public class EHPlayerState : MonoBehaviour
{
    #region events
    public UnityAction<int> OnMeterUpdated;
    public UnityAction<int> OnRoundWonEvent;
    public UnityAction<FComboData> OnComboCountUpdated;
    #endregion events
    
    public const int MaxMeterBars = 4;
    public const int MeterIncrements = 100;
    public int RoundsWon { get; private set; }
    public int TotalMeter { get; set; }

    public FComboData ComboData { get; private set; }
    

    public void IncrementMeter(int MeterToAdd)
    {
        TotalMeter = Mathf.Clamp(TotalMeter + MeterToAdd, 0, MaxMeterBars * MeterIncrements);
        OnMeterUpdated?.Invoke(TotalMeter);
    }

    public bool AttemptUseMeter(int RequiredBars)
    {
        if (RequiredBars <= 0) return false;

        if ((TotalMeter / MeterIncrements) >= RequiredBars)
        {
            TotalMeter -= (RequiredBars * MeterIncrements);
            OnMeterUpdated?.Invoke(TotalMeter);
            return true;
        }

        return false;
    }
    
    public int IncrementPlayerWonRound()
    {
        OnRoundWonEvent?.Invoke(++RoundsWon);
        return RoundsWon;
    }

    public void ResetComboCount()
    {
        SetComboCount(0, 0);
    }

    public void IncrementComboCount(int AttackDamage)
    {
        SetComboCount(ComboData.ComboCount + 1, ComboData.ComboDamage + AttackDamage);

    }

    private void SetComboCount(int NewComboCount, int NewComboDamage)
    {
        ComboData = new FComboData()
        {
            ComboCount = NewComboCount,
            ComboDamage = NewComboDamage
        };
        OnComboCountUpdated?.Invoke(ComboData);
    }
}
