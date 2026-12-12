using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.Controllers;
using EmptyHouseGames.ProjectHolo.GameplayEffects;
using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.Network;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;

namespace EmptyHouseGames.ProjectHolo.PlayerState
{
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
        /// <summary>
        /// Rollback id, set by EHGameSerializationManager when this is registered (its index in the registration list).
        /// Saved state refers to this object by this id. -1 while not registered.
        /// </summary>
        public int SimId { get; set; } = -1;

        private class EHPlayerStateStateHolder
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

        public FComboData r_ComboData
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

        // What the HUD pops up for this player. These are part of the simulation so the HUD can be redrawn from any
        // saved state: after a rollback, a popup for a hit that never happened is simply gone. Ticks are
        // GameState.r_SimulationTick values, -1 means never.
        private int ComboPopupTick = -1; // when the combo counter last popped (count went up past 1)
        private FComboData ComboPopupData; // the count and damage it shows, kept after the combo ends while it fades
        private bool ComboPopupBroken; // the combo hit the repeat limit (shown in the combo break color)
        private int EventNoticeTick = -1;
        private EEventNoticeType LastEventNoticeType;

        public int r_ComboPopupTick => ComboPopupTick;
        public FComboData r_ComboPopupData => ComboPopupData;
        public bool r_ComboPopupBroken => ComboPopupBroken;
        public int r_EventNoticeTick => EventNoticeTick;
        public EEventNoticeType r_LastEventNoticeType => LastEventNoticeType;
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
    
        public void IncrementPlayerWonRound()
        {
            // Increment outside the ?. call: with no subscribers, ?. skips evaluating its arguments too
            ++r_RoundsWon;
            OnRoundWonEvent?.Invoke(r_RoundsWon);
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
            SetComboCount(r_ComboData.ComboCount + 1, r_ComboData.ComboDamage + AttackDamage);
            if (Instigator == OwningController.PossessedCharacter)
            {
                int AttackId = OwningController.PossessedCharacter.ActorStateMachine.GetCurrentAnimationId();
                if (!ComboBreakInitiated && AttackId != 0)
                {
                    if (VerifyRepeatAttack(AttackId))
                    {
                        ComboBreakCount = r_ComboData.ComboCount;
                        ComboBreakInitiated = true;
                        ComboPopupBroken = true;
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
            return (r_ComboData.ComboCount - ComboBreakCount + 1);
        }

        public void IncrementBurst(float BurstAmount)
        {
            SetBurstValue(r_TotalBurst + BurstAmount);
        }

        /// <summary>
        /// Shows a notice (Counter, Break!) over this player's HUD
        /// </summary>
        public void TriggerEventNotice(EEventNoticeType NoticeType)
        {
            EventNoticeTick = EHGameInstance.Instance.GameState.r_SimulationTick;
            LastEventNoticeType = NoticeType;
            OnEventNotice?.Invoke(NoticeType);
        }

        private void SetComboCount(int NewComboCount, int NewComboDamage)
        {
            if (NewComboCount > 1)
            {
                // A new combo starts in the normal color
                if (r_ComboData.ComboCount <= 1) ComboPopupBroken = false;
                ComboPopupTick = EHGameInstance.Instance.GameState.r_SimulationTick;
                ComboPopupData = new FComboData() { ComboCount = NewComboCount, ComboDamage = NewComboDamage };
            }
            r_ComboData = new FComboData()
            {
                ComboCount = NewComboCount,
                ComboDamage = NewComboDamage
            };
            OnComboCountUpdated?.Invoke(r_ComboData);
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

        public void WriteState(EHStateWriter Writer)
        {
            Writer.Write(PlayerStateStateHolder.RoundsWon, "RoundsWon");
            Writer.Write(PlayerStateStateHolder.TotalMeter, "TotalMeter");
            Writer.Write(PlayerStateStateHolder.TotalBurst, "TotalBurst");
            Writer.Write(PlayerStateStateHolder.ComboData.ComboCount, "ComboCount");
            Writer.Write(PlayerStateStateHolder.ComboData.ComboDamage, "ComboDamage");
            // Combo repeat tracking feeds GetComboBreakPenalty (damage scaling).
            Writer.Write(ComboMoveTracker, "ComboMoveTracker");
            Writer.Write(ComboTrackerIndex, "ComboTrackerIndex");
            Writer.Write(ComboBreakCount, "ComboBreakCount");
            Writer.Write(ComboBreakInitiated, "ComboBreakInitiated");
            Writer.Write(ComboPopupTick, "ComboPopupTick");
            Writer.Write(ComboPopupData.ComboCount, "ComboPopupCount");
            Writer.Write(ComboPopupData.ComboDamage, "ComboPopupDamage");
            Writer.Write(ComboPopupBroken, "ComboPopupBroken");
            Writer.Write(EventNoticeTick, "EventNoticeTick");
            Writer.Write((int)LastEventNoticeType, "LastEventNoticeType");
        }

        public void ReadState(EHStateReader Reader)
        {
            PlayerStateStateHolder.RoundsWon = Reader.ReadInt();
            PlayerStateStateHolder.TotalMeter = Reader.ReadFloat();
            PlayerStateStateHolder.TotalBurst = Reader.ReadFloat();
            PlayerStateStateHolder.ComboData.ComboCount = Reader.ReadInt();
            PlayerStateStateHolder.ComboData.ComboDamage = Reader.ReadInt();
            Reader.ReadArrayInPlace(ComboMoveTracker);
            ComboTrackerIndex = Reader.ReadInt();
            ComboBreakCount = Reader.ReadInt();
            ComboBreakInitiated = Reader.ReadBool();
            ComboPopupTick = Reader.ReadInt();
            ComboPopupData.ComboCount = Reader.ReadInt();
            ComboPopupData.ComboDamage = Reader.ReadInt();
            ComboPopupBroken = Reader.ReadBool();
            EventNoticeTick = Reader.ReadInt();
            LastEventNoticeType = (EEventNoticeType)Reader.ReadInt();
        }
        #endregion override functions
    
        #region combo methods

        public float GetComboHitScale()
        {
            return ComboScaleManager.GetComboDecay(r_ComboData.ComboCount);
        }
        #endregion
    }

}