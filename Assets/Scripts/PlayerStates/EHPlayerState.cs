using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;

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

public enum EMeterType
{
    HitConfirm, // I Hit Opponent
    HitBlocked, // I Hit a blocking opponent
    WasHit, // Opponent hit me
    BlockedHit, // Opponent Hit me, but I blocked
    NoAdjustment, // Mainly used for debug purposes... 
}

public class EHPlayerState : MonoBehaviour, ITickable, ISerializable
{
    private class EHPlayerStateStateHolder : EHStateHolder
    {
        public int RoundsWon;
        public float TotalMeter;
        public float TotalBurst;
        public FComboData ComboData;
    }
    
    #region events
    public UnityAction<float> OnMeterUpdated;
    public UnityAction<int> OnRoundWonEvent;
    public UnityAction<float> OnBurstUpdated;
    public UnityAction<FComboData> OnComboCountUpdated;
    public UnityAction OnComboCountReset;
    public UnityAction OnComboBreakStarted;
    public UnityAction<EEventNoticeType> OnEventNotice;
    #endregion events
    
    public const int MaxMeterBars = 4;
    public const int MeterIncrements = 6000;
    public const float MaxBurst = 1000;

    public int r_RoundsWon
    {
        get => PlayerStateStateHolder.RoundsWon;
        private set => PlayerStateStateHolder.RoundsWon = value;
    }

    public float r_TotalMeter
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
    public EHBaseController OwningController;
    
    // Combo Tracker Values
    private int[] ComboMoveTracker = new int[4];
    private int ComboTrackerIndex = 0;
    private int ComboBreakCount; // the number of hits in the combo before the repeat condition was met
    private bool ComboBreakInitiated;
    [FormerlySerializedAs("ComboDecayManager")] [SerializeField] private EHComboManager ComboScaleManager;
    

    public void IncrementMeter(int MeterToAdd, EMeterType MeterType)
    {
        float MeterAdjustment = 0;
        switch (MeterType)
        {
            case EMeterType.HitConfirm:
                MeterAdjustment = 0.75f;
                break;
            case EMeterType.HitBlocked:
                MeterAdjustment = 0.2f;
                break;
            case EMeterType.WasHit:
                MeterAdjustment = 0.4f;
                break;
            case EMeterType.BlockedHit:
                MeterAdjustment = 0.2f;
                break;
            case EMeterType.NoAdjustment:
                MeterAdjustment = 1.0f;
                break;
            default:
                Debug.LogWarning("MeterType not defined: " + MeterType);
                break;
        }
        r_TotalMeter = Mathf.Clamp(r_TotalMeter + (MeterAdjustment * MeterToAdd), 0, MaxMeterBars * MeterIncrements);
        OnMeterUpdated?.Invoke(r_TotalMeter);
    }

    public void Initialize()
    {
        if (!OwningController) return;
        OwningController.PossessedCharacter.EffectManagerComponent.r_OnEffectRemoved += OnHitstunEnd;
    }

    public void SetMeterToMax()
    {
        IncrementMeter(MaxMeterBars * MeterIncrements, EMeterType.NoAdjustment);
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

    public static int MeterToBars(float Meter)
    {
        return (int)(Meter / MeterIncrements);
    }
    
    public int IncrementPlayerWonRound()
    {
        OnRoundWonEvent?.Invoke(++r_RoundsWon);
        return r_RoundsWon;
    }

    public void ResetComboCount()
    {
        SetComboCount(0, 0);
        ComboTrackerIndex = 0;
        for (int i = 0; i < ComboMoveTracker.Length; ++i) ComboMoveTracker[i] = 0;
        ComboBreakInitiated = false;
        ComboBreakCount = 0;
        OnComboCountReset?.Invoke();
    }

    public void IncrementComboCount(int AttackDamage, EHActor Instigator)
    {
        SetComboCount(ComboData.ComboCount + 1, ComboData.ComboDamage + AttackDamage);
        if (Instigator == OwningController.PossessedCharacter)
        {
            int AttackId = OwningController.PossessedCharacter.ActorStateMachine.GetCurrentAnimationId();
            if (!ComboBreakInitiated && AttackId != 0)
            {
                if (VerifyRepeatAttack(AttackId))
                {
                    ComboBreakCount = ComboData.ComboCount;
                    ComboBreakInitiated = true;
                    OnComboBreakStarted?.Invoke();
                }
            }
        }
    }

    private bool VerifyRepeatAttack(int AttackId)
    {
        bool isInAir = OwningController.PossessedCharacter.MovementComponent.r_IsInAir;
        if (ComboMoveTracker[ComboTrackerIndex] == AttackId) return false;
        if (!isInAir)
        {
            for (int i = 0; i < ComboMoveTracker.Length; ++i)
            {
                if (ComboMoveTracker[i] == AttackId) return true;
            }
        }
        ComboTrackerIndex++;
        ComboTrackerIndex %= ComboMoveTracker.Length;
        ComboMoveTracker[ComboTrackerIndex] = AttackId;
        return false;
    }

    public int GetComboBreakPenalty()
    {
        if (!ComboBreakInitiated) return 0;
        return (ComboData.ComboCount - ComboBreakCount + 1);
    }

    public void IncrementBurst(float BurstAmount)
    {
        SetBurstValue(r_TotalBurst + BurstAmount);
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

    private void OnHitstunEnd(EEffectType EffectType)
    {
        if (EffectType != EEffectType.HitStun) return;
        EHBaseController opponentController = EHGameInstance.Instance.GameState.GetOpponentController(OwningController);
        opponentController.PlayerState.ResetComboCount();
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
    
    #region combo methods

    public float GetComboHitScale()
    {
        return ComboScaleManager.GetComboDecay(ComboData.ComboCount);
    }
    #endregion
}
