using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using EmptyHouseGames.ProjectHolo.Network;
using UnityEngine.Events;

using EmptyHouseGames.ProjectHolo.CharacterComponent;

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

    public struct FPropertySerializeData
    {
        public int PropertyId;
        public AnimPropertyValue Value;
    }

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

        /// <param name="Frame">Frames since the clip started</param>
        /// <param name="LoopFrame">Frame within the current loop of the clip (same as Frame for clips that don't loop)</param>
        public void PlayEventAtFrame(int Frame, int LoopFrame)
        {
            // Events are not assumed to be sorted: a single out of order entry in the inspector would otherwise
            // stop every event after it from firing
            foreach (FAnimationEvent Event in AnimationEvents)
            {
                int CompareFrame = Event.RepeatOnLoop ? LoopFrame : Frame;
                if (Event.EventFrame == CompareFrame) Event.AnimationEvent?.Invoke();
            }
        }
    }

public class EHStateMachineStateHolder : EHStateHolder
{
    public int CurrentStateId;
    public int CurrentStateClipIndex;
    public int CurrentClipFrame;
    public int CurrentClipIndex;
    // The animation and time we last evaluated the Unity Animator at. Animation curves write gameplay values
    // (UseGravity, collider size, AnimHorizontalSpeed...) so a load must evaluate exactly this again
    public int LastPlayedAnimationHash;
    public float LastPlayedAnimationTime;
    public FPropertySerializeData[] SerializedProperties;
    public FBufferedInput[] BufferedInputs;

    public UnityAction<int, int> OnIntValueChangedDel;
    public UnityAction<int> OnStateChangedDel;
}


    public class EHStateMachine : EHActorComponent, ITickable, ISerializable, IRollbackState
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
        [SerializeField] private EHAnimClipEvent[] ClipEvents = Array.Empty<EHAnimClipEvent>();
#if UNITY_EDITOR
        // Used by the editor tool that moves Unity animation clip events onto the state machine
        public EHAnimClipEvent[] Editor_ClipEvents
        {
            get => ClipEvents;
            set => ClipEvents = value;
        }
#endif
        
        private Animator Anim;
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
            Anim = GetComponent<Animator>();
            ActorSprite = GetComponentInChildren<SpriteRenderer>();
            Anim.enabled = false;
            // Gameplay events live in ClipEvents and fire inside the game tick. Events left on animation clips would be
            // fired by the Animator instead, which a rollback can't control, so never let the Animator fire them.
            Anim.fireEvents = false;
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

            foreach (EHAnimClipEvent AnimationEvent in ClipEvents)
            {
                if (AnimationEvent.Clip)
                {
                    AnimationEvent.Name = AnimationEvent.Clip.name;
                }
            }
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

        public void UpdateAnimationFrame()
        {
            EvaluateTransitionState();
            CurrentClip.GetClipData(out int AnimationHash, out float AnimationTime);
            PlayAnimatorAt(AnimationHash, AnimationTime);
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

        public EHAnimClipEvent GetClipEventForClipId(AnimationClip Clip)
        {
            foreach (EHAnimClipEvent ClipEvent in ClipEvents)
            {
                if (ClipEvent.Clip == Clip)
                {
                    return ClipEvent;
                }
            }

            return null;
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
        /// Evaluates the Unity Animator at this animation and time, and remembers it so a rollback can evaluate the
        /// same thing again
        /// </summary>
        private void PlayAnimatorAt(int AnimationHash, float AnimationTime)
        {
            stateMachineStateHolder.LastPlayedAnimationHash = AnimationHash;
            stateMachineStateHolder.LastPlayedAnimationTime = AnimationTime;
            Anim.Play(AnimationHash, 0, AnimationTime);
            Anim.Update(0);
        }

        // Resets the state machine to the default state
        public void ResetToDefault()
        {
            SetState(DefaultStateId);
            CurrentClip.GetClipData(out int ClipId, out float AnimationTime);
            PlayAnimatorAt(ClipId, 0);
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

        public void GetCurrentAnimationStateInfo(out AnimatorStateInfo StateInfo)
        {
            StateInfo = Anim.GetCurrentAnimatorStateInfo(0);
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

        public bool UsesBinaryState => true;

        public void WriteState(EHStateWriter Writer)
        {
            CurrentClip.GetStateReloadData(out int StateClipIndex, out int ClipFrame, out int ClipIndex);
            Writer.Write(CurrentClip.StateId, "CurrentStateId");
            Writer.Write(StateClipIndex, "CurrentStateClipIndex");
            Writer.Write(ClipFrame, "CurrentClipFrame");
            Writer.Write(ClipIndex, "CurrentClipIndex");
            Writer.Write(stateMachineStateHolder.LastPlayedAnimationHash, "LastPlayedAnimationHash");
            Writer.Write(stateMachineStateHolder.LastPlayedAnimationTime, "LastPlayedAnimationTime");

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

        // Legacy holder path. Not used while UsesBinaryState is true; removed when the migration is finished
        public EHStateHolder SaveStateHolder()
        {
            CurrentClip.GetStateReloadData(out stateMachineStateHolder.CurrentStateClipIndex, 
                out stateMachineStateHolder.CurrentClipFrame, out stateMachineStateHolder.CurrentClipIndex );
            stateMachineStateHolder.SerializedProperties = new FPropertySerializeData[PropertyValues.Count];
            r_CurrentStateId = CurrentClip.StateId;
            int PropertyIndex = 0;
            foreach (var PropertyValue in PropertyValues)
            {
                stateMachineStateHolder.SerializedProperties[PropertyIndex++] = new FPropertySerializeData()
                {
                    PropertyId = PropertyValue.Key,
                    Value = PropertyValue.Value,
                };
            }

            stateMachineStateHolder.BufferedInputs = new FBufferedInput[BufferedInputs.Count];
            for (int i = 0; i < BufferedInputs.Count; ++i)
            {
                stateMachineStateHolder.BufferedInputs[i] = new FBufferedInput()
                {
                    PropertyId = BufferedInputs[i].PropertyId,
                    BufferedFrames = BufferedInputs[i].BufferedFrames,
                };
            }

            stateMachineStateHolder.OnStateChangedDel = OnStateChangedDel;
            stateMachineStateHolder.OnIntValueChangedDel = OnIntValueChangedDel;
            return stateMachineStateHolder;
        }

        public void LoadStateHolder(EHStateHolder ReloadState)
        {
            stateMachineStateHolder = (EHStateMachineStateHolder) ReloadState;
            CurrentClip.ResetStateForReload();
            CurrentClip = GetStateById(r_CurrentStateId);
            CurrentClip.LoadStateReloadData(r_CurrentStateClipIndex, r_CurrentClipFrame, r_CurrentClipIndex);
            OnStateChangedDel = stateMachineStateHolder.OnStateChangedDel;
            OnIntValueChangedDel = stateMachineStateHolder.OnIntValueChangedDel;
            foreach (FPropertySerializeData SerializedProperty in stateMachineStateHolder.SerializedProperties)
            {
                PropertyValues[SerializedProperty.PropertyId] = SerializedProperty.Value;
            }

            BufferedInputs.Clear();
            if (stateMachineStateHolder.BufferedInputs != null)
            {
                foreach (FBufferedInput SavedInput in stateMachineStateHolder.BufferedInputs)
                {
                    BufferedInputs.Add(new FBufferedInput()
                    {
                        PropertyId = SavedInput.PropertyId,
                        BufferedFrames = SavedInput.BufferedFrames,
                    });
                }
            }

            EvaluateAnimatorAfterLoad();
        }

        private void EvaluateAnimatorAfterLoad()
        {
            if (GetIsActorActive())
            {
                // Evaluate the Animator where it was when this state was saved: the last animation and time we played,
                // not the clip's current time (that has already moved on to the next frame).
                int AnimationHash = stateMachineStateHolder.LastPlayedAnimationHash;
                float AnimationTime = stateMachineStateHolder.LastPlayedAnimationTime;
                if (AnimationHash == 0)
                {
                    CurrentClip.GetClipData(out AnimationHash, out AnimationTime);
                }
                Anim.Play(AnimationHash, 0, AnimationTime);
                Anim.Update(0);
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

