using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using EmptyHouseGames.ProjectHolo.Network;
using UnityEngine.Events;

using EmptyHouseGames.ProjectHolo.CharacterComponent;
using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.Managers;

namespace EmptyHouseGames.ProjectHolo.Animation
{
    public enum EPropertyType
    {
        Bool = 0,
        Float = 1,
        Int = 2,
        Trigger = 3,
    }

    public enum EDrawOrder
    {
        Default             = 8, // Anything the default layer will be drawn under the main characters
        TopCharacter        = 6, 
        BottomCharacter     = 7,    
    }

    [Serializable]
    public class AnimProperty
    {
        public string PropertyName;
        public EPropertyType PropertyType;
    }

    public struct AnimPropertyValue
    {
        public EPropertyType PropertyType;
        public int IntValue;
        public float FloatValue;
        public bool BoolValue => IntValue != 0;

        public void ResetPropertyValue()
        {
            IntValue = 0;
            FloatValue = 0f;
        }
    }

    public struct FBufferedInput
    {
        public int PropertyId;
        public int BufferedFrames;
    }

    // Legacy: animation events used to be listed per prefab in EHStateMachine.ClipEvents. They now live on the clips as
    // Unity animation events and are baked into EHBakedAnimationSet. These types stay only so the migration
    // (ProjectHolo > Animation > Move State Machine Events To Clips) can read old prefabs
    [Serializable]
    public struct FAnimationEvent
    {
        public int EventFrame;
        [Tooltip("For looping clips: fire on every loop, like Unity animation events do. Off fires only on the first pass")]
        public bool RepeatOnLoop;
        public UnityEvent AnimationEvent;
    }

    [Serializable]
    public class EHAnimClipEvent
    {
        #if UNITY_EDITOR
        [HideInInspector] public string Name;
        #endif
        public AnimationClip Clip;
        public FAnimationEvent[] AnimationEvents;
    }

public class EHStateMachineStateHolder
{
    public int CurrentStateId;
    public int CurrentStateClipIndex;
    public int CurrentClipFrame;
    public int CurrentClipIndex;
    // The animation and time we last evaluated the Unity Animator at. Animation curves write gameplay values
    // (UseGravity, collider size, AnimHorizontalSpeed...) so a load must evaluate exactly this again
    public int LastPlayedAnimationHash;
    public float LastPlayedAnimationTime;
    // The same position as LastPlayedAnimationTime in frames since the clip started, for baked animation
    public int LastPlayedFrame;
}


    public class EHStateMachine : EHActorComponent, ITickable, ISerializable
    {
        #region replicated values
        private int r_CurrentStateId
        {
            get => stateMachineStateHolder.CurrentStateId;
            set => stateMachineStateHolder.CurrentStateId = value;
        }

        private int r_CurrentStateClipIndex
        {
            get => stateMachineStateHolder.CurrentStateClipIndex;
            set => stateMachineStateHolder.CurrentStateClipIndex = value;
        }

        private int r_CurrentClipFrame
        {
            get => stateMachineStateHolder.CurrentClipFrame;
            set => stateMachineStateHolder.CurrentClipFrame = value;
        }

        private int r_CurrentClipIndex
        {
            get => stateMachineStateHolder.CurrentClipIndex;
            set => stateMachineStateHolder.CurrentClipIndex = value;
        }
        #endregion
        
        private EHStateMachineStateHolder stateMachineStateHolder;
        public UnityAction<int, int> OnIntValueChangedDel;
        public UnityAction<int> OnStateChangedDel;
        
        [SerializeField] private TextAsset StateMachineJson;
        [SerializeField] private List<EHState> AllValidStates;
        [Tooltip("Legacy, no longer played. Animation events now live on the clips (Animation window) and are baked. " +
                 "Run ProjectHolo > Animation > Move State Machine Events To Clips to move these")]
        [SerializeField, HideInInspector] private EHAnimClipEvent[] ClipEvents = Array.Empty<EHAnimClipEvent>();
        [Tooltip("Per-frame animation data this state machine applies. Baked from Animation Controller by " +
                 "ProjectHolo > Animation > Bake All Animation Sets, which also assigns it here")]
        [SerializeField] private EHBakedAnimationSet BakedAnimations;
#if UNITY_EDITOR
        [Tooltip("Editor only: the controller that holds this actor's clips and states. It is never played; the baker reads " +
                 "it, prefab mode adds a temporary Animator with it so the Animation window can edit the clips, and " +
                 "Debug Validate Baked Animations plays it to compare against the baked data")]
        [SerializeField] private RuntimeAnimatorController AnimationController;
        public RuntimeAnimatorController Editor_AnimationController
        {
            get => AnimationController;
            set => AnimationController = value;
        }
        public EHBakedAnimationSet Editor_BakedAnimations
        {
            get => BakedAnimations;
            set => BakedAnimations = value;
        }
#endif
#if UNITY_EDITOR
        // Used by the editor tool that moves the legacy ClipEvents onto the clips
        public EHAnimClipEvent[] Editor_ClipEvents
        {
            get => ClipEvents;
            set => ClipEvents = value;
        }
#endif
        
        // Applies BakedAnimations. Null only when no set is assigned, and then nothing is animated
        private EHBakedAnimationPlayer BakedPlayer;
        // The baked animation events of each state, bound to this actor's components, by state hash
        private readonly Dictionary<int, FBoundAnimationEvent[]> AnimationEventsByStateHash = new Dictionary<int, FBoundAnimationEvent[]>();
        private SpriteRenderer ActorSprite;
        private EHState CurrentClip;
        private EHState AnyState;
        private int DefaultStateId;
        
        public EDrawOrder DrawOrder { get; private set; } = EDrawOrder.Default;

        private Dictionary<int, EHState> InstanceStateMap = new Dictionary<int, EHState>();
        private Dictionary<int, State> JsonStateMap = new Dictionary<int, State>();
        private Dictionary<int, AnimPropertyValue> PropertyValues = new Dictionary<int, AnimPropertyValue>();
        // The keys of PropertyValues, in a fixed order. The set of properties never changes after InitializeStateMachine, so
        // a save only needs the values, in this order
        private int[] PropertyIds = Array.Empty<int>();
        private List<FBufferedInput> BufferedInputs = new List<FBufferedInput>();

        #region monobehaviour methods
        protected override void Awake()
        {
            base.Awake();
            ActorSprite = GetComponentInChildren<SpriteRenderer>();
            // Captures the default values of every animated property, so it must run before anything animates
            if (BakedAnimations) BakedPlayer = new EHBakedAnimationPlayer(BakedAnimations, transform);
            else Debug.LogError($"{name}: no baked animation set is assigned, so it will not animate. " +
                                "Run ProjectHolo > Animation > Bake All Animation Sets", this);
#if UNITY_EDITOR
            if (BakedPlayer != null && DebugValidateBakedAnimations) CreateValidationAnimator();
            if (ClipEvents != null && ClipEvents.Length > 0)
            {
                Debug.LogError($"{name}: has {ClipEvents.Length} legacy ClipEvents entries, which no longer play. Run " +
                               "ProjectHolo > Animation > Move State Machine Events To Clips", this);
            }
#endif
            // Before InitializeStateMachine: the clip data looks its events up while initializing
            BindAnimationEvents();
            InitializeStateMachine();
            PropertyIds = new int[PropertyValues.Count];
            PropertyValues.Keys.CopyTo(PropertyIds, 0);
            
            stateMachineStateHolder = new EHStateMachineStateHolder();
            AssociatedActor.OnActorEnabled += OnActorEnabled;
        }

        private void OnActorEnabled(bool IsEnabled)
        { 
            if (IsEnabled) ResetToDefault();
        }

    #if UNITY_EDITOR
        [SerializeField]
        private bool LoadAllValidAnimations = false;

        private void OnValidate()
        {
            if (LoadAllValidAnimations && StateMachineJson)
            {
                AllValidStates.Clear();
                string StateMachineJsonPath = UnityEditor.AssetDatabase.GetAssetPath(StateMachineJson);
                string DirectoryName = Path.GetDirectoryName(StateMachineJsonPath);
                string[] AvailableStatePaths = UnityEditor.AssetDatabase.FindAssets("t:EHState", new [] { DirectoryName });
                foreach (string StatePath in AvailableStatePaths)
                {
                    EHState State = UnityEditor.AssetDatabase.LoadAssetAtPath<EHState>(
                        UnityEditor.AssetDatabase.GUIDToAssetPath(StatePath));
                    if (!State.DoNotCache) // Ignore states that are found in this director that have this value marked true 
                    {
                        AllValidStates.Add(State);
                    }
                }

                LoadAllValidAnimations = false;
            }
        }
    #endif

        private void OnDestroy()
        {
            foreach (var State in InstanceStateMap)
            {
                Destroy(State.Value);
            }
        }

        public void Tick()
        {
    #if UNITY_EDITOR
            ShowDebugAnimation();
    #endif
            if (ActorDeltaTime > 0)
            {
                UpdateAnimationFrame();
            }
            UpdateBufferedInputs();
        }
        #endregion monobehaviour methods

        // Characters stay in their idle during the countdown of a round. Inputs still set and buffer triggers as usual, so
        // what is left in the buffer when the fight starts comes out on its first frame
        private bool ShouldHoldTransitions()
        {
            if (AssociatedActor is not EHPlayableCharacter) return false;
            EHGameState GameState = EHGameInstance.Instance.GameState;
            return GameState && GameState.AreCharactersHeld();
        }

        public void UpdateAnimationFrame()
        {
            if (!ShouldHoldTransitions()) EvaluateTransitionState();
            CurrentClip.GetClipData(out int AnimationHash, out float AnimationTime);
            CurrentClip.GetClipFrame(out _, out int AnimationFrame);
            PlayAnimationAt(AnimationHash, AnimationTime, AnimationFrame);
            CurrentClip.TickState();
        }

        private void UpdateBufferedInputs()
        {
            if (BufferedInputs.Count == 0) return;
            for (int i = BufferedInputs.Count - 1; i >= 0; --i)
            {
                FBufferedInput BufferedInput = BufferedInputs[i];
                BufferedInput.BufferedFrames--;
                BufferedInputs[i] = BufferedInput;
                if (BufferedInput.BufferedFrames <= 0)
                {
                    CancelBufferedInput(i);
                }
            }
        }

        public void CancelBufferedInput(int BufferIndex)
        {
            ResetTrigger(BufferedInputs[BufferIndex].PropertyId);
            BufferedInputs.RemoveAt(BufferIndex);
        }

        public void CancelBufferedInputByPropertyId(int PropertyId)
        {
            for (int i = 0; i < BufferedInputs.Count; ++i)
            {
                if (BufferedInputs[i].PropertyId == PropertyId)
                {
                    CancelBufferedInput(i);
                    return;
                }
            }
        }
        
        private void EvaluateTransitionState()
        {
            int NextStateAny = AnyState.EvaluateExitState();
            if (NextStateAny != 0)
            {
                SetState(NextStateAny);
                return;
            }
            
            int NextStateId = CurrentClip.EvaluateExitState();
            if (NextStateId != 0)
            {
                SetState(NextStateId);
                return;
            }
        }

        private void InitializeStateMachine()
        {
            if (StateMachineJson == null)
            {
                Debug.LogWarning("There is no StateMachine Json Attached....");
                return;
            }
            
            StateMachine stateMachine = JsonUtility.FromJson<StateMachine>(StateMachineJson.text);
            DefaultStateId = Animator.StringToHash(stateMachine.DefaultState);
            if (stateMachine.AnimProperties != null)
            {
                foreach (AnimProperty Property in stateMachine.AnimProperties)
                {
                    int PropertyHash = Animator.StringToHash(Property.PropertyName);
                    if (PropertyValues.ContainsKey(PropertyHash))
                    {
                        Debug.LogWarning("InitializeStateMachine - Duplicate Value Detected: " + Property.PropertyName);
                        continue;
                    }
                    PropertyValues.Add(Animator.StringToHash(Property.PropertyName), new AnimPropertyValue()
                    {
                        //DebugPropertyName = Property.PropertyName,
                        PropertyType = Property.PropertyType
                    });
                }
            }
            
            // Initialize our main animation states
            if (stateMachine.States != null)
            {
                foreach (State state in stateMachine.States)
                {
                    int StateId = Animator.StringToHash(state.StateName);
                    if (JsonStateMap.ContainsKey(StateId))
                    {
                        Debug.LogWarning("InitializeStateMachine - Duplicate State Detected: " + state.StateName);
                        continue;
                    }
                    JsonStateMap.Add(StateId, state);
                }
            }
            // Initialize our Transition States
            if (stateMachine.Transitions != null)
            {
                foreach (State state in stateMachine.Transitions)
                {
                    int StateId = Animator.StringToHash(state.StateName);
                    if (JsonStateMap.ContainsKey(StateId))
                    {
                        Debug.LogWarning("InitializeStateMachine - Duplicate State Detected: " + state.StateName);
                        continue;
                    }

                    JsonStateMap.Add(StateId, state);
                    EHStateTransition StateTransition = ScriptableObject.CreateInstance<EHStateTransition>();
                    StateTransition.InitializeState(this, state);
                    InstanceStateMap.Add(StateId, StateTransition);
                }
            }
            // Initialize our AnyState
            if (stateMachine.AnyState != null)
            {
                AnyState = ScriptableObject.CreateInstance<EHStateTransition>();
                AnyState.InitializeState(this, stateMachine.AnyState);
            }
            else
            {
                AnyState = ScriptableObject.CreateInstance<EHStateNull>();
            }
            
            
            if (AllValidStates.Count <= 0)
            {
                Debug.LogWarning("No Valid States setup");
                return;
            }
            foreach (EHState State in AllValidStates)
            {
                EHState StateInstance = Instantiate(State);
                if (!JsonStateMap.ContainsKey(State.StateId))
                {
                    Debug.LogError($"Key Missing For State: {State.name}");
                }
                StateInstance.InitializeState(this, JsonStateMap[State.StateId]);
                InstanceStateMap.Add(State.StateId, StateInstance);
            }

            SetState(DefaultStateId);
        }

        private void BindAnimationEvents()
        {
            if (!BakedAnimations) return;
            FBoundAnimationEvent[][] Bound = EHAnimationEventBinder.BindAll(BakedAnimations, gameObject);
            for (int i = 0; i < Bound.Length; ++i)
            {
                // The first state with a hash wins, like EHBakedAnimationPlayer
                if (Bound[i].Length > 0) AnimationEventsByStateHash.TryAdd(BakedAnimations.Clips[i].StateHash, Bound[i]);
            }
        }

        /// <summary>
        /// The baked animation events of the clip with this hash (states are played by their clip's name), bound to this
        /// actor. Empty if it has none
        /// </summary>
        public FBoundAnimationEvent[] GetAnimationEvents(int ClipHashId)
        {
            return AnimationEventsByStateHash.TryGetValue(ClipHashId, out FBoundAnimationEvent[] Events)
                ? Events
                : EHAnimationEventBinder.NoEvents;
        }

        private void SetState(int NewStateId)
        {
            if (NewStateId == 0)
            {
                Debug.LogWarning("Attempting to Set an invalid state id: " + NewStateId);
                return;
            }
            EHState NewState = InstanceStateMap[NewStateId];
            if (!NewState) return;
            CurrentClip?.OnStateExit();
    #if UNITY_EDITOR
            if (DebugShowTransitionEvents && CurrentClip)
            {
                EHDebugUI.Instance.PrintMessage("Exiting State: " + CurrentClip.name, 1f);
            }
    #endif
            CurrentClip = NewState;
            if (CurrentClip.StateType == EStateType.StateTransition)
            {
                EvaluateTransitionState();
            }
            else
            {
                CurrentClip.OnStateEnter();
                OnStateChangedDel?.Invoke(CurrentClip.StateId);
            }
    #if UNITY_EDITOR
            if (DebugShowTransitionEvents)
            {
                EHDebugUI.Instance.PrintMessage("Entering State: " + CurrentClip.name);
            }
    #endif
        }

        /// <summary>
        /// Applies this animation at this time (normalized for the Animator, in frames for baked animation), and remembers
        /// it so a rollback can apply the same thing again
        /// </summary>
        private void PlayAnimationAt(int AnimationHash, float AnimationTime, int AnimationFrame)
        {
            stateMachineStateHolder.LastPlayedAnimationHash = AnimationHash;
            stateMachineStateHolder.LastPlayedAnimationTime = AnimationTime;
            stateMachineStateHolder.LastPlayedFrame = AnimationFrame;
            EvaluateAnimation(AnimationHash, AnimationTime, AnimationFrame);
        }

        private void EvaluateAnimation(int AnimationHash, float AnimationTime, int AnimationFrame)
        {
            if (BakedPlayer == null) return;
#if UNITY_EDITOR
            if (ValidationAnimator)
            {
                // Only the Animator drives the character while validating, and the baked frame is computed without being
                // written. Writing both would switch objects off and on within one tick when they disagree, and those
                // OnDisable/OnEnable side effects (EHHitboxComponent clears the opponents it already hit) break rollback.
                // Looping clips are evaluated at the wrapped time the bake uses (see Editor_TryGetValidationTime)
                if (!BakedPlayer.Editor_TryGetValidationTime(AnimationHash, AnimationFrame, out float ValidationTime))
                {
                    ValidationTime = AnimationTime;
                }
                ValidationAnimator.Play(AnimationHash, 0, ValidationTime);
                ValidationAnimator.Update(0);
                if (ValidateMismatchCount >= MaxValidateMismatchLogs) return;
                BakedPlayer.Editor_ReadCurrentValues(ValidateAnimatorValues);
                BakedPlayer.Editor_EvaluateFrame(AnimationHash, AnimationFrame, ValidateBakedValues);
                string Context = $"on {name}, state {CurrentClip?.name}, clip hash {AnimationHash}, frame {AnimationFrame}";
                ValidateMismatchCount += BakedPlayer.Editor_CompareValues(ValidateAnimatorValues, ValidateBakedValues,
                    Context, MaxValidateMismatchLogs - ValidateMismatchCount);
                return;
            }
#endif
            BakedPlayer.ApplyFrame(AnimationHash, AnimationFrame);
        }

        // Resets the state machine to the default state
        public void ResetToDefault()
        {
            SetState(DefaultStateId);
            CurrentClip.GetClipData(out int ClipId, out float AnimationTime);
            PlayAnimationAt(ClipId, 0, 0);
            foreach (var AnimPropertyKeyVal in PropertyValues)
            {
                AnimPropertyKeyVal.Value.ResetPropertyValue();
            }
        }

        public AnimPropertyValue GetAnimProperty(int PropertyId)
        {
            return PropertyValues[PropertyId];
        }
        
        // Please use only for debugging purposes. It is very inefficient to generate a hash every frame
        public void PlayState(string StateName)
        {
            PlayState(Animator.StringToHash(StateName));
        }

        public void PlayState(int StateHash)
        {
            SetState(StateHash);
        }

        public int GetCurrentAnimationId()
        {
            if (CurrentClip)
                return CurrentClip.StateId;
            return 0;
        }

        public void SetDrawOrder(EDrawOrder DrawOrder)
        {
            this.DrawOrder = DrawOrder;
            if (DrawOrder == EDrawOrder.TopCharacter)
            {
                ActorSprite.sortingOrder = 1;
            }

            if (DrawOrder == EDrawOrder.BottomCharacter)
            {
                ActorSprite.sortingOrder = 0;
            }
        }

        /// <summary>
        /// The animation state last applied and its normalized time: what the Animator would report as shortNameHash and
        /// normalizedTime. Read from the state machine, not the Animator, which baked animation never evaluates
        /// </summary>
        public void GetCurrentAnimationState(out int ShortNameHash, out float NormalizedTime)
        {
            ShortNameHash = stateMachineStateHolder.LastPlayedAnimationHash;
            NormalizedTime = stateMachineStateHolder.LastPlayedAnimationTime;
        }

        public EHState GetStateById(int StateId)
        {
            if (!InstanceStateMap.ContainsKey(StateId)) return null;
            
            return InstanceStateMap[StateId];
        }

        public MonoBehaviour BaseBehaviour => this;
        
        #region debugging
        [Header("Debug")]
        [SerializeField]
        private bool DebugShowTransitions; // Prints all possible transitions for this state
        
        [SerializeField]
        private bool DebugShowState; // Prints data about the current animation state

        [SerializeField] 
        private bool DebugShowTransitionEvents; // Prints when a transition even occurs

#if UNITY_EDITOR
        [Tooltip("Drive this actor with a temporary Animator playing Animation Controller instead of the baked data, and log " +
                 "every frame where the baked data would differ. Set before entering play mode")]
        [SerializeField]
        private bool DebugValidateBakedAnimations;
        private const int MaxValidateMismatchLogs = 100;
        private int ValidateMismatchCount;
        private Vector4[] ValidateAnimatorValues;
        private Vector4[] ValidateBakedValues;
        private Animator ValidationAnimator;

        // Adds an Animator that plays AnimationController, only for comparing against the baked data. It binds now, after
        // the baked player has read the default values, so both start from the same defaults
        private void CreateValidationAnimator()
        {
            if (!AnimationController)
            {
                Debug.LogWarning($"{name}: Debug Validate Baked Animations needs Animation Controller to be assigned", this);
                return;
            }
            ValidationAnimator = gameObject.AddComponent<Animator>();
            ValidationAnimator.hideFlags = HideFlags.DontSave;
            ValidationAnimator.runtimeAnimatorController = AnimationController;
            // It is only ever evaluated by hand, and must never fire the clips' animation events: EHStateMachine does
            ValidationAnimator.enabled = false;
            ValidationAnimator.fireEvents = false;
            ValidateAnimatorValues = new Vector4[BakedPlayer.ChannelCount];
            ValidateBakedValues = new Vector4[BakedPlayer.ChannelCount];
        }
#endif

        private void ShowDebugAnimation()
        {
            if (!DebugShowState) return;
            
            EHDebugUI.Instance.PrintMessage(CurrentClip.DebugString());
            // if (!DebugShowTransitions) return;
            // EHDebugUI.Instance.PrintMessage();
        }
        #endregion debugging

        #region anim properties

        public void SetFloat(int PropertyId, float Value)
        {
            if (!PropertyValues.ContainsKey(PropertyId))
            {
                Debug.LogWarning("Could not find Property Id: " + PropertyId);
                return;
            }
            AnimPropertyValue Property = PropertyValues[PropertyId];
            Property.FloatValue = Value;
            PropertyValues[PropertyId] = Property;
        }

        public float GetFloat(int PropertyId)
        {
            return PropertyValues[PropertyId].FloatValue;
        }

        public void SetInteger(int PropertyId, int Value)
        {
            if (!PropertyValues.ContainsKey(PropertyId))
            {
                Debug.LogWarning("Could not find Property ID: " + PropertyId);
                return;
            }

            AnimPropertyValue Property = PropertyValues[PropertyId];
            Property.IntValue = Value;
            PropertyValues[PropertyId] = Property;
            OnIntValueChangedDel?.Invoke(PropertyId, Value);
        }

        public void SetInteger(string PropertyId, int Value)
        {
            SetInteger(Animator.StringToHash(PropertyId), Value);
        }

        public int GetInteger(int PropertyId)
        {
            return PropertyValues[PropertyId].IntValue;
        }

        public int GetInteger(string PropertyId)
        {
            return GetInteger(Animator.StringToHash(PropertyId));
        }

        public void SetTrigger(int PropertyId, int BufferedFrames = -1)
        {
            SetBool(PropertyId, true);
            
            if (BufferedFrames > 0)
            {
                for (int i = 0; i < BufferedInputs.Count; ++i)
                {
                    if (BufferedInputs[i].PropertyId == PropertyId)
                    {
                        FBufferedInput BufferedInput = BufferedInputs[i];
                        BufferedInput.BufferedFrames = BufferedFrames;
                        BufferedInputs[i] = BufferedInput;
                        return;
                    }
                }
                BufferedInputs.Add(new FBufferedInput()
                {
                    PropertyId = PropertyId,
                    BufferedFrames = BufferedFrames,
                });
            }
        }

        public void ResetTrigger(int PropertyId)
        {
            SetBool(PropertyId, false);
            
        }

        public bool GetTrigger(int PropertyId)
        {
            return GetBool(PropertyId);
        }

        public void SetBool(int PropertyId, bool Value)
        {
            if (!PropertyValues.ContainsKey(PropertyId))
            {
                Debug.LogWarning("Could not find Property ID: " + PropertyId);
                return;
            }

            AnimPropertyValue PropertyValue = PropertyValues[PropertyId];
            PropertyValue.IntValue = Value ? 1 : 0;
            PropertyValues[PropertyId] = PropertyValue;
        }

        public bool GetBool(int PropertyId)
        {
            return PropertyValues[PropertyId].BoolValue;
        }

        public bool GetBool(string PropertyId)
        {
            return GetBool(Animator.StringToHash(PropertyId));
        }
        #endregion anim properties

        public void WriteState(EHStateWriter Writer)
        {
            CurrentClip.GetStateReloadData(out int StateClipIndex, out int ClipFrame, out int ClipIndex);
            Writer.Write(CurrentClip.StateId, "CurrentStateId");
            Writer.Write(StateClipIndex, "CurrentStateClipIndex");
            Writer.Write(ClipFrame, "CurrentClipFrame");
            Writer.Write(ClipIndex, "CurrentClipIndex");
            Writer.Write(stateMachineStateHolder.LastPlayedAnimationHash, "LastPlayedAnimationHash");
            Writer.Write(stateMachineStateHolder.LastPlayedAnimationTime, "LastPlayedAnimationTime");
            Writer.Write(stateMachineStateHolder.LastPlayedFrame, "LastPlayedFrame");

            Writer.WriteCount(PropertyIds.Length, "PropertyValues");
            for (int i = 0; i < PropertyIds.Length; ++i)
            {
                AnimPropertyValue Value = PropertyValues[PropertyIds[i]];
                Writer.Write(Value.IntValue);
                Writer.Write(Value.FloatValue);
            }

            Writer.WriteCount(BufferedInputs.Count, "BufferedInputs");
            for (int i = 0; i < BufferedInputs.Count; ++i)
            {
                Writer.Write(BufferedInputs[i].PropertyId);
                Writer.Write(BufferedInputs[i].BufferedFrames);
            }

            // Effects and alternating clips subscribe to these during a match
            Writer.WriteEvent(OnStateChangedDel, "OnStateChangedDel");
            Writer.WriteEvent(OnIntValueChangedDel, "OnIntValueChangedDel");
        }

        public void ReadState(EHStateReader Reader)
        {
            r_CurrentStateId = Reader.ReadInt();
            r_CurrentStateClipIndex = Reader.ReadInt();
            r_CurrentClipFrame = Reader.ReadInt();
            r_CurrentClipIndex = Reader.ReadInt();
            stateMachineStateHolder.LastPlayedAnimationHash = Reader.ReadInt();
            stateMachineStateHolder.LastPlayedAnimationTime = Reader.ReadFloat();
            stateMachineStateHolder.LastPlayedFrame = Reader.ReadInt();
            CurrentClip.ResetStateForReload();
            CurrentClip = GetStateById(r_CurrentStateId);
            CurrentClip.LoadStateReloadData(r_CurrentStateClipIndex, r_CurrentClipFrame, r_CurrentClipIndex);

            int PropertyCount = Reader.ReadCount();
            for (int i = 0; i < PropertyCount; ++i)
            {
                AnimPropertyValue Value = PropertyValues[PropertyIds[i]];
                Value.IntValue = Reader.ReadInt();
                Value.FloatValue = Reader.ReadFloat();
                PropertyValues[PropertyIds[i]] = Value;
            }

            BufferedInputs.Clear();
            int BufferedInputCount = Reader.ReadCount();
            for (int i = 0; i < BufferedInputCount; ++i)
            {
                BufferedInputs.Add(new FBufferedInput()
                {
                    PropertyId = Reader.ReadInt(),
                    BufferedFrames = Reader.ReadInt(),
                });
            }

            OnStateChangedDel = Reader.ReadEvent<UnityAction<int>>();
            OnIntValueChangedDel = Reader.ReadEvent<UnityAction<int, int>>();
            EvaluateAnimatorAfterLoad();
        }

        private void EvaluateAnimatorAfterLoad()
        {
            if (GetIsActorActive())
            {
                // Apply the animation where it was when this state was saved: the last animation and time we played,
                // not the clip's current time (that has already moved on to the next frame). With baked animation this
                // is one table lookup per animated property instead of an Animator evaluation.
                int AnimationHash = stateMachineStateHolder.LastPlayedAnimationHash;
                float AnimationTime = stateMachineStateHolder.LastPlayedAnimationTime;
                int AnimationFrame = stateMachineStateHolder.LastPlayedFrame;
                if (AnimationHash == 0)
                {
                    CurrentClip.GetClipData(out AnimationHash, out AnimationTime);
                    CurrentClip.GetClipFrame(out _, out AnimationFrame);
                }
                EvaluateAnimation(AnimationHash, AnimationTime, AnimationFrame);
            }
        }
    }

#region json state machine

    public enum EConditionType : byte
    {
        Equal      = 0,
        NotEqual   = 1,
        Greater    = 2,
        Lesser     = 3,
    }

    [Serializable]
    public class Condition
    {
        public string PropertyName;
        public EConditionType ConditionType;
        public float Value;
    }

    [Serializable]
    public class Transition
    {
        public string StateName;
        public bool HasExitTime;
        public int ExitClipIndex = -1;
        public Condition[] Conditions = Array.Empty<Condition>();
    }

    [Serializable]
    public class State
    {
        public string StateName;
        public Transition[] Transitions;
    }

    [Serializable]
    public class StateMachine
    {
        public AnimProperty[] AnimProperties;
        public string DefaultState;
        public State AnyState;
        public State[] States;
        public State[] Transitions;
    }
#endregion
}

