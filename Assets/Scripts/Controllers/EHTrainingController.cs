using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.DataTables;
using EmptyHouseGames.ProjectHolo.GameplayEffects;
using EmptyHouseGames.ProjectHolo.Managers;

using UnityEngine;
using EmptyHouseGames.ProjectHolo.Network;
using UnityEngine.Events;

namespace EmptyHouseGames.ProjectHolo.Controllers
{
    public enum ERecordingState
    {
        None,
        Recording,
        Playback
    }
    
    // We may have to include something to swap between different types of controllers for our training mode in the future...
    public class EHTrainingController : EHBaseController, ISerializable, IRollbackState
    {
        /// <summary>
        /// Rollback id, set by EHGameSerializationManager when this is registered (its index in the registration list).
        /// Saved state refers to this object by this id. -1 while not registered.
        /// </summary>
        public int SimId { get; set; } = -1;

        #region rollback
        // The dummy's inputs are produced by the simulation (TickInput, reactions to being hit, scripted supers), so
        // its timers and the inputs it has written around the current frame are game state.
        // Recording state is NOT saved: recording/playback is started by the player's button presses, which happen
        // outside the game tick, and a rollback must not undo them.
        private class TrainingControllerStateHolder : EHStateHolder
        {
            public int BlockFirstTimer;
            public EButtonInput ButtonInput;
            public int BurstFrame;
            public ushort LastHitFrame;
            public int BlockAfterHitTimer;
            public int SuperTimer;
            public int InputWindowStartFrame;
            public EButtonInput[] InputWindow;

            protected override void CopyCollections()
            {
                InputWindow = (EButtonInput[])InputWindow?.Clone();
            }
        }

        // Inputs the dummy writes go at most this far from the current frame (scripted supers write ~11 frames ahead,
        // wake-up reactions write a few frames back)
        private const int InputWindowFramesBefore = 8;
        private const int InputWindowFramesAfter = 40;
        private TrainingControllerStateHolder trainingStateHolder = new TrainingControllerStateHolder();

        public override bool IsSimulationDriven => true;

        public bool UsesBinaryState => true;

        public void WriteState(EHStateWriter Writer)
        {
            Writer.Write(BlockFirstTimer, "BlockFirstTimer");
            Writer.Write((byte)ButtonInput, "ButtonInput");
            Writer.Write(BurstFrame, "BurstFrame");
            Writer.Write(LastHitFrame, "LastHitFrame");
            Writer.Write(BlockAfterHitTimer, "BlockAfterHitTimer");
            Writer.Write(SuperTimer, "SuperTimer");
            // The dummy's inputs around the current frame: the AI writes inputs ahead of the current frame
            int WindowStartFrame = CurrentFrame - InputWindowFramesBefore;
            Writer.Write(WindowStartFrame, "InputWindowStartFrame");
            for (int i = 0; i < InputWindowFramesBefore + InputWindowFramesAfter; ++i)
            {
                Writer.Write((byte)GetButtonInputAtFrame(WindowStartFrame + i), "InputWindow");
            }
        }

        public void ReadState(EHStateReader Reader)
        {
            BlockFirstTimer = Reader.ReadInt();
            ButtonInput = (EButtonInput)Reader.ReadByte();
            BurstFrame = Reader.ReadInt();
            LastHitFrame = Reader.ReadUShort();
            BlockAfterHitTimer = Reader.ReadInt();
            SuperTimer = Reader.ReadInt();
            int WindowStartFrame = Reader.ReadInt();
            // While recording, the player's device writes this dummy's inputs (outside the game tick), so they are
            // device inputs and must not be undone. The bytes are still read so the reader stays in step
            bool RestoreInputs = RecordingState != ERecordingState.Recording;
            for (int i = 0; i < InputWindowFramesBefore + InputWindowFramesAfter; ++i)
            {
                EButtonInput Input = (EButtonInput)Reader.ReadByte();
                if (RestoreInputs) AssignButtonInputAtFrame(WindowStartFrame + i, Input);
            }
        }

        // Legacy holder path. Not used while UsesBinaryState is true; removed when the migration is finished
        public EHStateHolder SaveStateHolder()
        {
            trainingStateHolder.BlockFirstTimer = BlockFirstTimer;
            trainingStateHolder.ButtonInput = ButtonInput;
            trainingStateHolder.BurstFrame = BurstFrame;
            trainingStateHolder.LastHitFrame = LastHitFrame;
            trainingStateHolder.BlockAfterHitTimer = BlockAfterHitTimer;
            trainingStateHolder.SuperTimer = SuperTimer;

            int WindowLength = InputWindowFramesBefore + InputWindowFramesAfter;
            if (trainingStateHolder.InputWindow == null || trainingStateHolder.InputWindow.Length != WindowLength)
            {
                trainingStateHolder.InputWindow = new EButtonInput[WindowLength];
            }
            trainingStateHolder.InputWindowStartFrame = CurrentFrame - InputWindowFramesBefore;
            for (int i = 0; i < WindowLength; ++i)
            {
                trainingStateHolder.InputWindow[i] = GetButtonInputAtFrame(trainingStateHolder.InputWindowStartFrame + i);
            }
            return trainingStateHolder;
        }

        public void LoadStateHolder(EHStateHolder ReloadState)
        {
            trainingStateHolder = ReloadState as TrainingControllerStateHolder;
            if (trainingStateHolder == null) return;
            BlockFirstTimer = trainingStateHolder.BlockFirstTimer;
            ButtonInput = trainingStateHolder.ButtonInput;
            BurstFrame = trainingStateHolder.BurstFrame;
            LastHitFrame = trainingStateHolder.LastHitFrame;
            BlockAfterHitTimer = trainingStateHolder.BlockAfterHitTimer;
            SuperTimer = trainingStateHolder.SuperTimer;
            // While recording, the player's device writes this dummy's inputs (outside the game tick), so they are
            // device inputs and must not be undone
            if (trainingStateHolder.InputWindow == null || RecordingState == ERecordingState.Recording) return;
            for (int i = 0; i < trainingStateHolder.InputWindow.Length; ++i)
            {
                AssignButtonInputAtFrame(trainingStateHolder.InputWindowStartFrame + i, trainingStateHolder.InputWindow[i]);
            }
        }
        #endregion rollback

        private const int BlockFirstTimeToWait = 20;
        private int BlockFirstTimer = 0;
        private EButtonInput ButtonInput;
        private int BurstFrame = -1;
        private const int FramesToWaitForBurst = 30;
        private ushort LastHitFrame;// Frame of when the player was hit last
        private int BlockAfterHitTimer;
        private int SuperTimer;
        
        
        protected void Start()
        {
            OnTrainingSettingsSet();
            EHTrainingGameState TrainingState = GetTrainingGameState();
            TrainingState.OnTrainingSettingsUpdated += OnTrainingSettingsSet;
            TrainingState.OnResetRound += OnResetTraining;
        }

        // private void Update()
        // {
        //     if (Keyboard.current.gKey.wasPressedThisFrame)
        //     {
        //         int Delay = 5;
        //
        //         PerformActionForFrames(EButtonInput.Down, Delay + 1);
        //         PerformActionForFrames(EButtonInput.Down | EButtonInput.Left, Delay + 2);
        //         PerformActionForFrames(EButtonInput.Left, Delay + 3);
        //         PerformActionForFrames(EButtonInput.None, Delay + 4);
        //         PerformActionForFrames(EButtonInput.Down, Delay + 5);
        //         PerformActionForFrames(EButtonInput.Down | EButtonInput.Left, Delay + 6);
        //         PerformActionForFrames(EButtonInput.Left, Delay + 7);
        //         PerformActionForFrames(EButtonInput.Light, Delay + 10);
        //         PerformActionForFrames(EButtonInput.None, Delay + 11);
        //     }
        // }
        //
        public override void TickInput()
        {
            if (RecordingState != ERecordingState.None) return;
            
            if (SuperTimer > 0)
            {
                SuperTimer--;
                if (SuperTimer == 0)
                {
                    OnTrainingSettingsSet();
                }
                return;
            }
            base.TickInput();
        }
        
        private void PerformActionForFrames(EButtonInput ActionToPerform, int DelayFrames = 0)
        {
            AssignButtonInputAtFrame(CurrentFrame + DelayFrames, ActionToPerform);
        }

        private int Temp_WaitTimeForFireball;

        public override void Tick()
        {
            base.Tick();
            if (RecordingState == ERecordingState.Playback)
            {
                int FrameIndex = GetRecordingIndex();
                if (FrameIndex >= RecordingData.RecordingLength)
                {
                    EndPlayback();
                    return;
                }
                AssignTrueButtonInputAtFrame(CurrentFrame, RecordingData.ControllerInputs[FrameIndex]);
                return;
            }
            if (BlockFirstTimer > 0) BlockFirstTimer--;
            if (BlockAfterHitTimer > 0) BlockAfterHitTimer--;
        }

        public override void OnCharacterWasPossessed()
        {
            PossessedCharacter.CharacterDamageComponent.OnCharacterHitEarly += OnCharacterWasHit;
            PossessedCharacter.EffectManagerComponent.r_OnEffectRemoved += OnHitstunEffectRemoved;
        }

        private void OnResetTraining()
        {
            OnTrainingSettingsSet();
        }
        
        public void OnTrainingSettingsSet()
        {
            EHTrainingGameState GameState = GetTrainingGameState();
            AssignTrueButtonInputAtFrame(GameState.r_CurrentFrame - 1, EButtonInput.None);
            ButtonInput = EButtonInput.None;
            switch (GameState.StanceType)
            {
                case EOpponentStanceType.Standing:
                    break;
                case EOpponentStanceType.Crouching:
                    ButtonInput = EButtonInput.Down;
                    break;
                case EOpponentStanceType.Jumping:
                    ButtonInput = EButtonInput.Up;
                    break;
            }
        }
        

        public void OnCharacterWasHit(FHitData HitData)
        {
            if (RecordingState != ERecordingState.None) return;
            
            if (BurstFrame < EHGameInstance.Instance.GameState.r_CurrentFrame)
            {
                BurstFrame = EHGameInstance.Instance.GameState.r_CurrentFrame + FramesToWaitForBurst;
            }

            EHTrainingGameState TrainingGameState = GetTrainingGameState();
            if (TrainingGameState.BlockType == EOpponentBlock.None) return;
            
            EHBaseController OpponentController = GetOpponentController();
            if (!OpponentController)
            {
                Debug.LogWarning("Opponent Controller Not Found...");
                return;
            }
            if (TrainingGameState.BlockType == EOpponentBlock.BlockAll || (TrainingGameState.BlockType == EOpponentBlock.BlockFirst && BlockFirstTimer <= 0) ||
                TrainingGameState.BlockType == EOpponentBlock.BlockAfterFirst && BlockAfterHitTimer > 0)
            {
                FVector2 OpponentLocation = OpponentController.PossessedCharacter.r_Position;
                bool IsOpponentOnLeft = (PossessedCharacter.r_Position.X - OpponentLocation.X) > 0f;
                ButtonInput = CurrentInput;
                ButtonInput |= IsOpponentOnLeft ? EButtonInput.Right : EButtonInput.Left;
                if (HitData.AttackHeight == EAttackHeight.Low)
                    ButtonInput |= EButtonInput.Down;
                else
                {
                    ButtonInput &= ~EButtonInput.Down;
                }
                if (CurrentInput == ButtonInput)
                {
                    return;
                }
                AssignButtonInputAtFrame(CurrentFrame, ButtonInput);
                PossessedCharacter.CharacterInputComponent.OnPressedInputEvent(ButtonInput);
            }
        }

        protected override EButtonInput GetCurrentInputState()
        {
            return ButtonInput;
        }

        private EHTrainingGameState GetTrainingGameState()
        {
            return (EHTrainingGameState)EHGameInstance.Instance.GameState;
        }


        private void OnHitstunEffectRemoved(EEffectType EffectType)
        {
            if (RecordingState != ERecordingState.None) return;
            
            if (EffectType != EEffectType.HitStun) return;
            
            EButtonInput ReactionInput = EButtonInput.None;
            EHTrainingGameState GameState = GetTrainingGameState();
            switch (GameState.OpponentAwakeType)
            {
                case EOpponentAwakeType.None: break;
                case EOpponentAwakeType.Attack:
                    ReactionInput = EButtonInput.Light;
                    break;
                case EOpponentAwakeType.Grab:
                    ReactionInput = EButtonInput.Light | EButtonInput.Special;
                    break;
                case EOpponentAwakeType.Burst:
                    ReactionInput = EButtonInput.FaceButtons;
                    break;
                case EOpponentAwakeType.BackStep:
                    EHPlayableCharacter OpponentCharacter = GetOpponentController().PossessedCharacter;
                    bool IsOpponentOnLeft = (PossessedCharacter.r_Position.X - OpponentCharacter.r_Position.X) > 0f;
                    ReactionInput = EButtonInput.Medium | EButtonInput.Heavy |
                                    (IsOpponentOnLeft ? EButtonInput.Right : EButtonInput.Left);
                    break;
                    case EOpponentAwakeType.Super:
                        ApplySuper(PossessedCharacter.GetCharacterType());
                    break;
            }

            switch (GameState.BlockType)
            {
                case EOpponentBlock.BlockFirst:
                    BlockFirstTimer = BlockFirstTimeToWait;
                    break;
                case EOpponentBlock.BlockAfterFirst:
                    BlockAfterHitTimer = BlockFirstTimeToWait;
                    break;
            }
            OnTrainingSettingsSet(); // Reset the button input to the current training setting
            for (int i = 0; i < EHBaseController.InputButtonDelay; ++i)
            {
                AssignTrueButtonInputAtFrame(GameState.r_CurrentFrame - i, ButtonInput | ReactionInput);
            }
        }

        public void ApplySuper(ECharacterType CharacterType)
        {
            int Offset = PossessedCharacter.MovementComponent.r_IsFacingLeft ? 4 : 0;
            int RightInt = (int) EButtonInput.Right;
            int LeftInt = (int) EButtonInput.Left;
            switch (CharacterType)
            {
                case ECharacterType.Kiara:
                    AssignTrueButtonInputAtFrame(CurrentFrame + 0, EButtonInput.None);
                    AssignTrueButtonInputAtFrame(CurrentFrame + 1, (EButtonInput)(LeftInt + Offset));
                    AssignTrueButtonInputAtFrame(CurrentFrame + 2, (EButtonInput)(LeftInt + Offset) | EButtonInput.Down);
                    AssignTrueButtonInputAtFrame(CurrentFrame + 3, EButtonInput.Down);
                    AssignTrueButtonInputAtFrame(CurrentFrame + 4, EButtonInput.Down | (EButtonInput)(RightInt - Offset));
                    AssignTrueButtonInputAtFrame(CurrentFrame + 5, (EButtonInput)(RightInt - Offset));
                    AssignTrueButtonInputAtFrame(CurrentFrame + 6, EButtonInput.Light);
                    SuperTimer = 8;
                    return;
                case ECharacterType.Ina:
                    AssignTrueButtonInputAtFrame(CurrentFrame + 0, EButtonInput.None);
                    AssignTrueButtonInputAtFrame(CurrentFrame + 1, EButtonInput.Down);
                    AssignTrueButtonInputAtFrame(CurrentFrame + 2, EButtonInput.Down | (EButtonInput) (RightInt - Offset));
                    AssignTrueButtonInputAtFrame(CurrentFrame + 3, (EButtonInput) (RightInt - Offset));
                    AssignTrueButtonInputAtFrame(CurrentFrame + 4, EButtonInput.None);
                    AssignTrueButtonInputAtFrame(CurrentFrame + 5, EButtonInput.Down);
                    AssignTrueButtonInputAtFrame(CurrentFrame + 6, EButtonInput.Down | (EButtonInput) (RightInt - Offset));
                    AssignTrueButtonInputAtFrame(CurrentFrame + 7, (EButtonInput) (RightInt - Offset));
                    AssignTrueButtonInputAtFrame(CurrentFrame + 8, EButtonInput.Light);
                    SuperTimer = 10;
                    return;
                case ECharacterType.Gura:
                    AssignTrueButtonInputAtFrame(CurrentFrame + 0, EButtonInput.None);
                    AssignTrueButtonInputAtFrame(CurrentFrame + 1, EButtonInput.Down);
                    AssignTrueButtonInputAtFrame(CurrentFrame + 2, EButtonInput.Down | (EButtonInput) (RightInt - Offset));
                    AssignTrueButtonInputAtFrame(CurrentFrame + 3, (EButtonInput) (RightInt - Offset));
                    AssignTrueButtonInputAtFrame(CurrentFrame + 4, EButtonInput.Light | EButtonInput.Special);
                    SuperTimer = 6;
                    return;
            }
        }
        
        #region controller recording

        private const int MaxRecordingLength = 600;
        public UnityAction<ERecordingState> OnRecordingStateUpdated;
        public ERecordingState RecordingState { get; private set; }
        private FRecordingData RecordingData;
        
        struct FRecordingData
        {
            public int RecordingLength;
            public EButtonInput[] ControllerInputs;
        }
        private int RecordingStartFrame;

        public void UpdateRecordedInput(EButtonInput ButtonInput)
        {
            int FrameIndex = GetRecordingIndex();
            if (FrameIndex >= MaxRecordingLength)
            {
                EndRecording();
                return;
            }
            AssignTrueButtonInputAtFrame(CurrentFrame, ButtonInput);
            RecordingData.ControllerInputs[FrameIndex] = ButtonInput;
        }
        
        public void BeginRecording()
        {
            if (RecordingState != ERecordingState.None) return;
            SetRecordingState(ERecordingState.Recording);
            RecordingData = new FRecordingData()
            {
                RecordingLength = 0,
                ControllerInputs = new EButtonInput[MaxRecordingLength]
            };
            RecordingStartFrame = EHGameInstance.Instance.GameState.r_CurrentFrame;
        }

        public void EndRecording()
        {
            if (RecordingState != ERecordingState.Recording) return;
            int FrameLength = GetRecordingIndex();
            RecordingData.RecordingLength = FrameLength;
            SetRecordingState(ERecordingState.None);
        }

        public void BeginPlayback()
        {
            if (RecordingData.RecordingLength == 0) return;
            if (RecordingState != ERecordingState.None) return;
            SetRecordingState(ERecordingState.Playback);
            RecordingStartFrame = EHGameInstance.Instance.GameState.r_CurrentFrame;
            
        }

        public int GetRecordingIndex() => CurrentFrame - RecordingStartFrame;
        public int GetMaxRecordingTime() => MaxRecordingLength;
        public int GetPlaybackLength() => RecordingData.RecordingLength;

        public void EndPlayback()
        {
            if (RecordingState != ERecordingState.Playback) return;
            SetRecordingState(ERecordingState.None);
        }

        private void SetRecordingState(ERecordingState NewState)
        {
            if (RecordingState == NewState)
            {
                return;
            }
            RecordingState = NewState;
            OnRecordingStateUpdated?.Invoke(NewState);
        }
        #endregion
    }
}
