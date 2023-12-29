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

public enum EEventNoticeType
{
    Counter,
    ThrowBreak,
}
public class EHPlayerState : MonoBehaviour, ITickable, ISerializable
{
    private class EHPlayerStateStateHolder : EHStateHolder
    {
        public int RoundsWon;
        public int TotalMeter;
        public float TotalBurst;
        public FComboData ComboData;
    }
    
    #region events
    public UnityAction<int> OnMeterUpdated;
    public UnityAction<int> OnRoundWonEvent;
    public UnityAction<float> OnBurstUpdated;
    public UnityAction<FComboData> OnComboCountUpdated;
    public UnityAction<EEventNoticeType> OnEventNotice;
    #endregion events
    
    public const int MaxMeterBars = 4;
    public const int MeterIncrements = 100;
    public const float MaxBurst = 1000;

    public int r_RoundsWon
    {
        get => PlayerStateStateHolder.RoundsWon;
        private set => PlayerStateStateHolder.RoundsWon = value;
    }

    public int r_TotalMeter
    {
        get => PlayerStateStateHolder.TotalMeter;
        private set => PlayerStateStateHolder.TotalMeter = value;
    }

    public float r_TotalBurst
    {
        get => PlayerStateStateHolder.TotalBurst;
        private set => PlayerStateStateHolder.TotalBurst = value;
    }

    public FComboData ComboData
    {
        get => PlayerStateStateHolder.ComboData;
        private set => PlayerStateStateHolder.ComboData = value;
    }
    private EHPlayerStateStateHolder PlayerStateStateHolder = new EHPlayerStateStateHolder();
    private int NumberOfFramesToFillBurst = 3600;
    

    public void IncrementMeter(int MeterToAdd)
    {
        r_TotalMeter = Mathf.Clamp(r_TotalMeter + MeterToAdd, 0, MaxMeterBars * MeterIncrements);
        OnMeterUpdated?.Invoke(r_TotalMeter);
    }

    public void SetMeterToMax()
    {
        IncrementMeter(MaxMeterBars * MeterIncrements);
    }

    public bool AttemptUseMeter(int RequiredBars)
    {
        if (RequiredBars <= 0) return false;

        if (MeterToBars(r_TotalMeter) >= RequiredBars)
        {
            r_TotalMeter -= (RequiredBars * MeterIncrements);
            OnMeterUpdated?.Invoke(r_TotalMeter);
            return true;
        }

        return false;
    }

    public static int MeterToBars(int Meter)
    {
        return Meter / MeterIncrements;
    }
    
    public int IncrementPlayerWonRound()
    {
        OnRoundWonEvent?.Invoke(++r_RoundsWon);
        return r_RoundsWon;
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
        return r_TotalBurst >= MaxBurst;
    }

    public void ResetBurst()
    {
        SetBurstValue(0);
    }

    public void SetBurstToMax()
    {
        SetBurstValue(MaxBurst);
    }

    public void SetBurstValue(float NewBurstValue)
    {
        float PreviousBurstValue = r_TotalBurst;
        r_TotalBurst = NewBurstValue;
        if (PreviousBurstValue != r_TotalBurst) OnBurstUpdated?.Invoke(r_TotalBurst);
    }
    #region override functions
    protected void Awake()
    {
        SetBurstValue(MaxBurst);
    }

    public void Tick()
    {
        float PreviousBurstValue = r_TotalBurst;
        SetBurstValue(Mathf.Clamp(r_TotalBurst + MaxBurst / NumberOfFramesToFillBurst, 0, MaxBurst));
    }

    public MonoBehaviour BaseBehaviour => this;

    public void LoadStateHolder(EHStateHolder ReloadState)
    {
        PlayerStateStateHolder = (EHPlayerStateStateHolder) ReloadState;
    }

    public EHStateHolder SaveStateHolder()
    {
        return PlayerStateStateHolder;
    }
    #endregion override functions
}
