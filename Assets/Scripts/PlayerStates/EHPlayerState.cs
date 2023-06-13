using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public struct FComboData
{
    public int ComboCount;
    public int ComboDamage;
}
public class EHPlayerState : MonoBehaviour, ITickable
{
    #region events
    public UnityAction<int> OnMeterUpdated;
    public UnityAction<int> OnRoundWonEvent;
    public UnityAction<float> OnBurstUpdated;
    public UnityAction<FComboData> OnComboCountUpdated;
    #endregion events
    
    public const int MaxMeterBars = 4;
    public const int MeterIncrements = 100;
    public const float MaxBurst = 1000;
    public int RoundsWon { get; private set; }
    public int TotalMeter { get; set; }
    public float TotalBurst { get; set; }
    public FComboData ComboData { get; private set; }
    private int NumberOfFramesToFillBurst = 3600;
    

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

    public bool IsBurstAvailable()
    {
        return TotalBurst >= MaxBurst;
    }

    public void ResetBurst()
    {
        SetBurstValue(0);
    }

    public void SetBurstValue(float NewBurstValue)
    {
        float PreviousBurstValue = TotalBurst;
        TotalBurst = NewBurstValue;
        if (PreviousBurstValue != TotalBurst) OnBurstUpdated?.Invoke(TotalBurst);
    }
    #region override functions

    protected void Awake()
    {
        SetBurstValue(MaxBurst);
    }

    public void Tick()
    {
        float PreviousBurstValue = TotalBurst;
        SetBurstValue(Mathf.Clamp(TotalBurst + MaxBurst / NumberOfFramesToFillBurst, 0, MaxBurst));
    }

    public MonoBehaviour BaseBehaviour => this;

    #endregion override functions
}
