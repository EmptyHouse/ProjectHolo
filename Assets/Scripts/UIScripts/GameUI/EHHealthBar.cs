using EmptyHouseGames.ProjectHolo.Network;
using EmptyHouseGames.ProjectHolo.CharacterComponent;
using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.Controllers;
using EmptyHouseGames.ProjectHolo.DataTables;
using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.PlayerState;
using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.UI.Game
{
    public class EHHealthBar : MonoBehaviour, ITickable, ISerializable, IRollbackTestIgnored
    {
        /// <summary>
        /// Rollback id, set by EHGameSerializationManager when this is registered (its index in the registration list).
        /// Saved state refers to this object by this id. -1 while not registered.
        /// </summary>
        public int SimId { get; set; } = -1;

        public class HealthStateHolder
        {
            public bool IsMovingTowardCurrentHealth;
            public int LastHealthUpdate;
        }

        [Tooltip("The display for our character actual remaining health")]
        [SerializeField] private EHSlider TopSliderBar;
        [Tooltip("The display for our character's potential remaining health")]
        [SerializeField] private EHSlider BottomSlider;
    
        [Header("Burst Values")]
        [Tooltip("Display to show when our burst mechanic is available")]
        [SerializeField] private EHSlider BurstSlider;
        [SerializeField] private Sprite MaxBurstSprite;
        [SerializeField] private Sprite ChargingBurstSprite;
        [SerializeField] private float HealthDecrementRate = 1000f;

        // Member variables
        private HealthStateHolder healthStateHolder = new HealthStateHolder();
        private EHDamageableComponent CachedCharacterDamageComponent;

        private bool Training_ResetHealth; // Primarily used for training

        private bool r_MovingTowardCurrentHealth
        {
            get => healthStateHolder.IsMovingTowardCurrentHealth;
            set => healthStateHolder.IsMovingTowardCurrentHealth = value;
        }

        private int r_LastHealthUpdate
        {
            get => healthStateHolder.LastHealthUpdate;
            set => healthStateHolder.LastHealthUpdate = value;
        }


        public void InitializeHealthBar(EHPlayableCharacter Character)
        {
            if (Character == null)
            {
                Debug.LogWarning("Character was null.....");
                return;
            }
            EHDamageableComponent CharacterDamageableComponent = Character.GetComponent<EHDamageableComponent>();
            if (CharacterDamageableComponent == null)
            {
                Debug.LogWarning("Character '" + Character.name + "' did not have a Damageable Component attached. Cannot track health in UI component");
                return;
            }
            CachedCharacterDamageComponent = CharacterDamageableComponent;
            CharacterDamageableComponent.r_OnHealthUpdatedEvent += OnCharacterHealthUpdated;
            TopSliderBar.SetMaxValue(CharacterDamageableComponent.GetMaxHealth());
            TopSliderBar.SetValue(CharacterDamageableComponent.r_Health);
            BottomSlider.SetMaxValue(CharacterDamageableComponent.GetMaxHealth());
            BottomSlider.SetValue(CharacterDamageableComponent.r_Health);

            EHPlayerState AssociatedPlayerState = Character.CharacterController.PlayerState;
            Character.CharacterDamageComponent.OnTrainingHealthReset += OnTrainingHealthReset;
            BurstSlider.SetMaxValue((int)EHPlayerState.MaxBurst);
            OnBurstMeterUpdated((int)AssociatedPlayerState.r_TotalBurst);
            AssociatedPlayerState.OnBurstUpdated += OnBurstMeterUpdated;

            EHBaseController OpponentController =
                EHGameInstance.Instance.GameState.GetOpponentController(AssociatedPlayerState.OwningController);
        
            OpponentController.PlayerState.OnComboCountReset += OnComboResetValue;// Listen to the opponent to know 
        }

        public void OnCharacterHealthUpdated(FHitData HitData)
        {
            TopSliderBar.SetValue(CachedCharacterDamageComponent.r_Health);
            if (BottomSlider.GetValue() < TopSliderBar.GetValue()) BottomSlider.SetValue(TopSliderBar.GetValue());
            if (Training_ResetHealth)
            {
                BottomSlider.SetValue(CachedCharacterDamageComponent.GetMaxHealth());
                Training_ResetHealth = false;
                r_MovingTowardCurrentHealth = false;
            }
        }

        private void OnBurstMeterUpdated(float BurstValue)
        {
            BurstSlider.SetValue((int)BurstValue);
            BurstSlider.SetFillImage(BurstValue < EHPlayerState.MaxBurst ? ChargingBurstSprite : MaxBurstSprite);
        }

        public void Tick()
        {
            if (r_MovingTowardCurrentHealth)
            {
                int BottomSliderValue = BottomSlider.GetValue();
                int TopSliderValue = r_LastHealthUpdate;
                int UpdatedValue =
                    (int) Mathf.MoveTowards(BottomSliderValue, TopSliderValue, HealthDecrementRate);
                BottomSlider.SetValue(UpdatedValue);
                if (UpdatedValue <= TopSliderValue) r_MovingTowardCurrentHealth = false;
            }
        }

        private void OnComboResetValue()
        {
            r_MovingTowardCurrentHealth = true;
            if (!Training_ResetHealth) r_LastHealthUpdate = CachedCharacterDamageComponent.r_Health;
        }

        private void OnTrainingHealthReset()
        {
            Training_ResetHealth = true;
        }

        MonoBehaviour ITickable.BaseBehaviour => this;
    
        #region serialization functions
        public void WriteState(EHStateWriter Writer)
        {
            Writer.Write(healthStateHolder.IsMovingTowardCurrentHealth, "IsMovingTowardCurrentHealth");
            Writer.Write(healthStateHolder.LastHealthUpdate, "LastHealthUpdate");
            Writer.Write(Training_ResetHealth, "Training_ResetHealth");
        }

        public void ReadState(EHStateReader Reader)
        {
            healthStateHolder.IsMovingTowardCurrentHealth = Reader.ReadBool();
            healthStateHolder.LastHealthUpdate = Reader.ReadInt();
            Training_ResetHealth = Reader.ReadBool();
        }
        #endregion

    }
}