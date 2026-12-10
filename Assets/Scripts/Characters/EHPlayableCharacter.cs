using EmptyHouseGames.ProjectHolo.CharacterComponent;
using EmptyHouseGames.ProjectHolo.Controllers;
using EmptyHouseGames.ProjectHolo.DataTables;
using EmptyHouseGames.ProjectHolo.GameplayEffects;
using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.Physics;
using EmptyHouseGames.ProjectHolo.PlayerState;
using EmptyHouseGames.ProjectHolo.Training;
using EmptyHouseGames.ProjectHolo.World;

using UnityEngine;
using EmptyHouseGames.ProjectHolo.Network;
using UnityEngine.Events;

namespace EmptyHouseGames.ProjectHolo.Characters
{
    public struct FCharacterStatData
    {
        public int Value;
    }

    public enum ECharacterType : byte
    {
        Gura = 0,
        Ina = 1,
        Kiara = 2,
    }

    public class EHPlayableCharacter : EHActor, ITickable
    {
        protected class PlayableCharacterStateHolder : ActorStateHolder
        {
            public FCharacterStatData[] CharacterStats;
            public bool IsAttacking;

            protected override void CopyCollections()
            {
                base.CopyCollections();
                // Stats are changed in place (SetCharacterStatInt), so a save must not share the live array
                if (CharacterStats != null) CharacterStats = (FCharacterStatData[])CharacterStats.Clone();
            }
        }
        
        private static readonly int Anim_CharacterWin = Animator.StringToHash("Win");
        private static readonly int Anim_MeterCount = Animator.StringToHash("EXBars");

        public UnityAction OnCharacterResetEvent; // Only used for training. Does not need to be serialized
        
        public enum ECharacterStats : byte
        {
            Health,
            MaxHealth,
            Stamina,
            Size,
        }

        

        private PlayableCharacterStateHolder playableCharacterStateHolder;
        [SerializeField] 
        private EHEffect EXEffect;
        [Tooltip("The character id associated with our character. Can be used to gather information from various tables")]
        [SerializeField]
        private string CharacterId;
        [SerializeField] private ECharacterType CharacterType;

        [Header("Rollback")]
        [Tooltip("Projectiles/FX this character can spawn during a match. They are created at match start so nothing has to be instantiated mid-match")]
        [SerializeField] private EHSpawnableActor[] PrewarmSpawnables = new EHSpawnableActor[0];
        [Tooltip("Effects this character can apply during a match. They are created at match start so nothing has to be instantiated mid-match")]
        [SerializeField] private EHEffect[] PrewarmEffects = new EHEffect[0];
        [Tooltip("How many instances of each prewarmed object/effect to create")]
        [SerializeField] private int PrewarmCount = 2;

        public EHBaseController CharacterController { get; private set; }
        public EHBoxCollider2D BoxCollider2D { get; private set; }
        public EHCharacterAttackComponent AttackComponent { get; private set; }
        public EHCharacterDamageableComponent CharacterDamageComponent { get; private set; }
        public EHPlayableCharacter CachedOpponent { get; private set; }
        public EHMovementComponent MovementComponent { get; private set; }
        public EHCharacterPalette CharacterPalette { get; private set; }
        public EHCharacterInputComponent CharacterInputComponent { get; private set; }
        public EHProjectileLaunchComponent ProjectileLaunchComponent { get; private set; }
        public FCharacterStatData[] r_CharacterStats
        {
            get => playableCharacterStateHolder.CharacterStats;
            set => playableCharacterStateHolder.CharacterStats = value;
        }
        public bool IsAttacking 
        { 
            get => playableCharacterStateHolder.IsAttacking;
            set => playableCharacterStateHolder.IsAttacking = value;
        }

        #region override methods
        protected override void Awake()
        {
            base.Awake();
            BoxCollider2D = GetComponent<EHBoxCollider2D>();
            AttackComponent = GetComponent<EHCharacterAttackComponent>();
            if (DamageComponent)
            {
                CharacterDamageComponent = (EHCharacterDamageableComponent)DamageComponent;
            }
            EHCharacterData characterDataEntry = EHGameInstance.Instance.DataTableManager.GetCharacterDataById(CharacterId);
            MovementComponent = GetComponent<EHMovementComponent>();
            CharacterPalette = GetComponent<EHCharacterPalette>();
            CharacterInputComponent = GetComponent<EHCharacterInputComponent>();
            playableCharacterStateHolder = (PlayableCharacterStateHolder)actorStateHolder;
            ProjectileLaunchComponent = GetComponent<EHProjectileLaunchComponent>();
            if (characterDataEntry != null)
            {
                AttackComponent.SetCharacterAttackTable(characterDataEntry.CharacterAttackTable);
            }
            CharacterDamageComponent.r_OnDeadEvent += OnCharacterDeadEvent;
            InitializeTrainingHitstunMeter();
        }
        
        protected virtual void Start()
        {
            EHBaseController OpponentController = EHGameInstance.Instance.GameState.GetOpponentController(CharacterController);
            if (OpponentController == null)
            {
                Debug.LogError("Opponent Controller was not valid");
                return;
            }
            CachedOpponent = OpponentController.PossessedCharacter;
            
            // Setup the character's shadow
            EHCharacterShadow CharacterShadow = GetComponentInChildren<EHCharacterShadow>();
            if (CharacterShadow)
            {
                CharacterShadow.AssociatedCharacter = this;
                CharacterShadow.transform.SetParent(null);
            }
            else
            {
                Debug.LogWarning("No Character Shadow was set up for " + name);
            }
        }

        public virtual void Tick()
        {
            CheckOpponentDirection();
        }

        protected override SceneComponentState InitializeActorStateHolder()
        {
            return new PlayableCharacterStateHolder();
        }

        #endregion override methods
        /**
         * Allows the appropriate controller to possess our character
         */
        public void PossessCharacter(EHBaseController CharacterController)
        {
            this.CharacterController = CharacterController;
            CharacterController.PossessedCharacter = this;
            CharacterController.OnCharacterWasPossessed();
            CharacterController.PlayerState.OnMeterUpdated += OnMeterUpdated;
        }
        
        /**
         * Return our character Id
         */
        public string GetCharacterId()
        {
            return CharacterId;
        }

        /**
         * Checks whether or not our character should change directions based on the orientation of our opponent.
         * NOTE: since this only relates to the two characters on the screen, this seemed like the appropriate place to put this
         */
        public void CheckOpponentDirection(bool ForceChangeDirection = false)
        {
            // Might need an event to tell the animator to turn around if in a valid state
            float Offset = CachedOpponent.r_Position.X - r_Position.X;
            if (MovementComponent.r_IsFacingLeft)
            {
                if (Offset > 0)
                {
                    MovementComponent.SetIsFacingLeft(false, ForceChangeDirection);
                }
            }
            else
            {
                if (Offset < 0)
                {
                    MovementComponent.SetIsFacingLeft(true, ForceChangeDirection);
                }
            }
        }

        public int GetCharacterStatInt(byte CharacterStat)
        {
            if (CharacterStat < 0 || CharacterStat >= r_CharacterStats.Length)
            {
                Debug.LogWarning("Invalid stat was passed in");
                return 0;
            }

            return r_CharacterStats[CharacterStat].Value;
        }

        public void SetCharacterStatInt(byte CharacterStat, int Value)
        {
            if (CharacterStat < 0 || CharacterStat >= r_CharacterStats.Length)
            {
                Debug.LogWarning("Invalid Stat was passed in");
                return;
            }

            r_CharacterStats[CharacterStat].Value = Value;
        }
        
        public void SetLocationIgnoreSweep(FVector2 Location)
        {
            r_Position = Location;
            BoxCollider2D?.UpdateColliderSize();
        }

        public int GetHealth() => CharacterDamageComponent.r_Health;
        public int GetMaxHealth() => r_CharacterStats[(int) ECharacterStats.MaxHealth].Value;
        public void SetMaxHealth(int Value) => SetCharacterStatInt((byte) ECharacterStats.MaxHealth, Value);
        public int GetStamina() => r_CharacterStats[(int) ECharacterStats.Stamina].Value;
        public void SetStamina(int Value) => SetCharacterStatInt((byte) ECharacterStats.Stamina, Value);
        public ECharacterType GetCharacterType() => CharacterType;

        /// <summary>
        /// Fills the spawn pool with everything this character can spawn. Called once at match start
        /// </summary>
        public void PrewarmSpawnPool(EHSpawnPoolManager SpawnPoolManager)
        {
            SpawnPoolManager.PrewarmEffect(EXEffect, PrewarmCount);
            foreach (EHSpawnableActor Spawnable in PrewarmSpawnables)
            {
                SpawnPoolManager.PrewarmObject(Spawnable, PrewarmCount);
            }
            foreach (EHEffect Effect in PrewarmEffects)
            {
                SpawnPoolManager.PrewarmEffect(Effect, PrewarmCount);
            }
        }

        public void ResetPlayerCharacter()
        {
            ActorStateMachine.ResetToDefault();
            SpriteComponent.material.SetColor("_Color", new Color(1, 1, 1, 1));
            ActorPhysics.r_Velocity = Vector2.zero;
            CharacterDamageComponent.ResetDamageComponent();
            EffectManagerComponent.RemoveAllEffects();
            CharacterController.PlayerState.ResetComboCount(); 
            // Updating meter every round to be sure
            CharacterController.PlayerState.IncrementMeter(0, EMeterType.NoAdjustment);
            CharacterInputComponent.ResetCharacterInput();
            OnCharacterResetEvent?.Invoke();
        }

        public void OnCharacterBurst()
        {
            MovementComponent.OnAirStopMovement();
            EffectManagerComponent.RemoveEffectByType(EEffectType.Knockback);
            CharacterController.PlayerState.ResetBurst();
        }

        public bool CanCharacterBurst()
        {
            return CharacterController.PlayerState.IsBurstAvailable();
        }

        public void OnHardLanding()
        {
            EHLocalGameMode LocalGameMode = (EHLocalGameMode)EHGameInstance.Instance.GameMode;
            LocalGameMode.MainGameCamera.StartCameraShake();
        }

        private void OnCharacterDeadEvent(EHAttackComponent Instigator)
        {
            SpriteComponent.material.SetColor("_Color", new Color(.4f, .4f, .4f, 1));
        }

        private void OnMeterUpdated(float CurrentMeter)
        {
            ActorStateMachine.SetInteger(Anim_MeterCount, EHPlayerState.MeterToBars(CurrentMeter));
        }

        public void OnBeginEXMove(int BarsToUse)
        {
            EHEffect Effect = EHGameInstance.Instance.SpawnPoolManager.SpawnEffect(EXEffect);
            CharacterController.PlayerState.AttemptUseMeter(BarsToUse);
            EffectManagerComponent.ApplyEffect(Effect);
        }

        public FVector2 GetActorCenterPoint()
        {
            return BoxCollider2D.GetCenterPosition();
        }

        public virtual void OnCharacterWin()
        {
            ActorStateMachine.SetTrigger(Anim_CharacterWin);
        }

        public void InitializeTrainingHitstunMeter()
        {
            if (EHGameInstance.Instance.GameMode is EHTrainingGameMode)
            {
                EHTrainingGameMode TrainingGameMode = (EHTrainingGameMode) EHGameInstance.Instance.GameMode;
                EHTrainingHitstunMeter Meter = TrainingGameMode.GetTrainingHitstunMeter();
                EHTrainingHitstunMeter NewMeter = Instantiate(Meter, transform);

                NewMeter.transform.localPosition = Vector3.zero;
                NewMeter.InitializeHistunMeter(this);
            }
        }

        #region rollback state
        protected override System.Type BinaryStateType => typeof(PlayableCharacterStateHolder);

        protected override void WriteStateFields(EHStateWriter Writer)
        {
            base.WriteStateFields(Writer);
            FCharacterStatData[] Stats = playableCharacterStateHolder.CharacterStats;
            int Count = Stats?.Length ?? 0;
            Writer.WriteCount(Count, "CharacterStats");
            for (int i = 0; i < Count; ++i)
            {
                Writer.Write(Stats[i].Value, "CharacterStats");
            }
            Writer.Write(playableCharacterStateHolder.IsAttacking, "IsAttacking");
        }

        protected override void ReadStateFields(EHStateReader Reader)
        {
            base.ReadStateFields(Reader);
            int Count = Reader.ReadCount();
            FCharacterStatData[] Stats = playableCharacterStateHolder.CharacterStats;
            // The stats array keeps its size for the match, so this only allocates if it was never created
            if ((Stats?.Length ?? 0) != Count)
            {
                Stats = Count > 0 ? new FCharacterStatData[Count] : null;
                playableCharacterStateHolder.CharacterStats = Stats;
            }
            for (int i = 0; i < Count; ++i)
            {
                Stats[i].Value = Reader.ReadInt();
            }
            playableCharacterStateHolder.IsAttacking = Reader.ReadBool();
        }
        #endregion rollback state

        public override void LoadStateHolder(EHStateHolder ReloadedState)
        {
            base.LoadStateHolder(ReloadedState);
            playableCharacterStateHolder = ReloadedState as PlayableCharacterStateHolder;
        }
    }

}
