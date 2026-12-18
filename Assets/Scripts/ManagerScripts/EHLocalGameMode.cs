using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;


using EmptyHouseGames.ProjectHolo.Core;
using EmptyHouseGames.ProjectHolo.Animation;
using EmptyHouseGames.ProjectHolo.Camera;
using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.Controllers;
using EmptyHouseGames.ProjectHolo.DataTables;
using EmptyHouseGames.ProjectHolo.Debugging;
using EmptyHouseGames.ProjectHolo.GameplayEffects;
using EmptyHouseGames.ProjectHolo.Network;
using EmptyHouseGames.ProjectHolo.PlayerState;
using EmptyHouseGames.ProjectHolo.Replay;
using EmptyHouseGames.ProjectHolo.UI.Game;
using EmptyHouseGames.ProjectHolo.UI.HUD;
using EmptyHouseGames.ProjectHolo.World;
using UnityEngine.Serialization;

namespace EmptyHouseGames.ProjectHolo.Managers
{
    public class EHLocalGameMode : EHBaseGameMode, ISerializable
    {
        /// <summary>
        /// Rollback id, set by EHGameSerializationManager when this is registered (its index in the registration list).
        /// Saved state refers to this object by this id. -1 while not registered.
        /// </summary>
        public int SimId { get; set; } = -1;

        private class GameModeStateHolder
        {
            public int FramesPassed;
        }
        #region debug 
        [SerializeField]
        protected EHMatchConfig DebugGameConfig = new EHMatchConfig();

        #endregion debug

        #region member variables
        public EHGameWorld GameWorldSettings { get; private set; }

        [Header("Match State Times")] 
        [SerializeField] private int PregameFrameCount = 300;
        [SerializeField] private int IntroFrameCount = 90;
        [SerializeField] private int RoundStartFrameCount = 60;
        [SerializeField] private int EndRoundFrameCount = 60;
        [SerializeField] private int EndRoundTransitionFrameCount = 60;
        [SerializeField] private int EndMatchFrameCount = 120;
        [FormerlySerializedAs("EndMatchWinPose")] [SerializeField] private int EndMatchWinPoseFrameCount = 150;
        [SerializeField] private int EndMatchTransitionFrameCount = 180;

        private GameModeStateHolder gameModeStateHolder;

        private int FramesPassed
        {
            get => gameModeStateHolder.FramesPassed;
            set => gameModeStateHolder.FramesPassed = value;
        }
    
        // DEBUG remove this later...
        [SerializeField] protected SceneField CharacterSelectReturnToScene;

        #endregion member variables

        #region game managers

        private struct FTickableWrapper
        {
            // The simulation tick (EHGameState.r_SimulationTick) this tickable was registered on (put in the pending list)
            public int TickRequested;
            // The simulation tick it moved from the pending list into the tick list (end of that tick's UpdateGameFrame)
            public int TickAdded;
            public ITickable Tickable;
        }
        public EHFollowCamera MainGameCamera { get; private set; }
        // A list of all our tickable actors in the game
        private List<FTickableWrapper> TickableActorList = new List<FTickableWrapper>();
        private List<FTickableWrapper> PendingTickableActorList = new List<FTickableWrapper>();
        private List<EHActor> ActiveActors = new List<EHActor>();
    
        // Premade Effects. May want to move this somewhere else later...
        public EHKnockbackEffect DefaultKnockbackEffect { get; private set; }
        public EHHitstunEffect DefaultHitstunEffect { get; private set; }
        public EHHitFreezeEffect DefaultHitFreezEffect { get; private set; }
        #endregion game managers

        #region monobehaviour methods

        protected override void Awake()
        {
            base.Awake();
            // Need to set up default scriptable objects for the spawn pool. May move this later
            DefaultKnockbackEffect = ScriptableObject.CreateInstance<EHKnockbackEffect>();
            DefaultKnockbackEffect.name = "KnockbackEffect";
            DefaultHitstunEffect = ScriptableObject.CreateInstance<EHHitstunEffect>();
            DefaultHitstunEffect.name = "HitstunEffect";
            DefaultHitFreezEffect = ScriptableObject.CreateInstance<EHHitFreezeEffect>();
            DefaultHitFreezEffect.name = "HitFreezeEffect";
        }

        // The game ticks from FixedUpdate, not Update: one tick per fixed step (1/60 s, or slower in training slow
        // motion), however fast the game renders. Unity runs as many fixed steps per rendered frame as real time requires.
        protected override void FixedUpdate()
        {
            base.FixedUpdate();
            // EHDebugUI.Instance.PrintMessage($"Tickable Actor List: {TickableActorList.Count}");
            // EHDebugUI.Instance.PrintMessage($"Serialized Object List: {Debug_GameSerializationManager.DebugSerializedObjectCount()}");
            // EHDebugUI.Instance.PrintMessage($"Frame: {GameState.r_CurrentFrame}");
            if (IsRollbackTestEnabled())
            {
                RunRollbackTestFrame();
            }
            TickGameFrame();
        }

        /// <summary>
        /// True while we are re-simulating frames after a rollback. Anything that should only happen once per real
        /// frame (reading hardware input, sounds, HUD effects) should check this.
        /// </summary>
        public bool IsResimulating { get; protected set; }

        /// <summary>
        /// True while the current game mode is re-simulating frames after a rollback. Use this to skip things that
        /// should only happen once (sounds, screen shake, HUD popups) without needing a reference to the game mode.
        /// </summary>
        public static bool IsResimulatingFrame
        {
            get
            {
                EHGameInstance GameInstance = EHGameInstance.Instance;
                return GameInstance && GameInstance.GameMode is EHLocalGameMode LocalGameMode && LocalGameMode.IsResimulating;
            }
        }

        /// <summary>
        /// Every serializable in the match is registered here. Saving only happens in online matches and when the
        /// rollback test is enabled, so in a normal local match this only costs the list of registrations.
        /// </summary>
        protected readonly EHGameSerializationManager GameSerializationManager = new EHGameSerializationManager();

        // Whole rollback: load + destroying newer objects + re-simulating every frame (includes Rollback.Save/Load)
        private static readonly ProfilerMarker RollbackAndReplayMarker = new ProfilerMarker("Rollback.RollbackAndReplay");
        private static readonly ProfilerMarker RollbackTestMarker = new ProfilerMarker("Rollback.EditorTest");

        /// <summary>
        /// Restores the save taken before the given frame was simulated, then re-simulates up to where we were.
        /// Replayed frames are saved again so later rollbacks use the corrected timeline.
        /// </summary>
        /// <returns>False if there was no save for that frame. Nothing is changed in that case</returns>
        protected bool RollbackAndReplay(int Frame)
        {
            using ProfilerMarker.AutoScope MarkerScope = RollbackAndReplayMarker.Auto();
            int RealCurrentTick = GameState.r_SimulationTick;
            if (!GameSerializationManager.LoadGameStateAtFrame(Frame, out int SavedTick))
            {
                return false;
            }
            RemoveObjectsCreatedAfterTick(SavedTick);

            // Replay exactly as many ticks as we rewound. Counting ticks instead of frames means this always
            // ends, even if a replayed frame ends the round (frames stop advancing between rounds).
            IsResimulating = true;
            try
            {
                int TicksToReplay = RealCurrentTick - SavedTick;
                for (int i = 0; i < TicksToReplay; ++i)
                {
                    if (GameState.IsRoundRunning())
                    {
                        GameSerializationManager.SaveGameState();
                    }
                    int FrameToReplay = GameState.r_CurrentFrame;
                    TickGameFrame();
                    if (UndoFrameIfRoundEndWasBlocked(FrameToReplay))
                    {
                        break;
                    }
                }
            }
            finally
            {
                IsResimulating = false;
            }
            // The HUD skips replayed frames; redraw it from the corrected state now in case no real frame follows
            if (EHGameInstance.Instance.GameHUD is EHGameHUD GameHUD)
            {
                GameHUD.RefreshFromGameState(false);
            }
            return true;
        }

        // Set when a frame tried to end the round while CanEndRound was false
        private bool WasRoundEndBlocked;

        /// <summary>
        /// False while the round may not end yet. Online, a KO that relies on a guessed input might turn out to be wrong,
        /// and ending a round can't be undone.
        /// </summary>
        protected virtual bool CanEndRound() => true;

        /// <summary>
        /// Called after rewinding a frame that would have ended the round too early
        /// </summary>
        protected virtual void OnRoundEndBlocked(int Frame) { }

        /// <summary>
        /// If the frame that was just simulated tried to end the round but wasn't allowed to, rewinds to before it.
        /// </summary>
        /// <returns>True if the frame was undone</returns>
        protected bool UndoFrameIfRoundEndWasBlocked(int Frame)
        {
            if (!WasRoundEndBlocked) return false;
            WasRoundEndBlocked = false;
            if (!GameSerializationManager.LoadGameStateAtFrame(Frame, out int SavedTick))
            {
                Debug.LogError($"Could not undo the end of the round: no saved state for frame {Frame}");
                return false;
            }
            RemoveObjectsCreatedAfterTick(SavedTick);
            foreach (EHBaseController Controller in GameState.PlayerControllers)
            {
                Controller.PossessedCharacter.ClearDeadColor();
            }
            OnRoundEndBlocked(Frame);
            return true;
        }

        #region rollback test
        // Editor-only test that checks the game can roll back and replay without changing the outcome.
        // Turn it on with the "Rollback Test" options on the EHCheatComponent in the scene. While it runs:
        // every N frames we record a checksum of the whole game state, roll back K frames, replay them with the
        // same inputs, and check the checksum matches. A mismatch means some state is not saved/restored correctly,
        // or the simulation does something that is not deterministic. The log names the objects and fields that differ.
        private int RollbackTestFrameCounter;
        private int RollbackTestsPassed;
        private int RollbackTestsFailed;
        private int RollbackTestsSkipped;

        /// <summary>
        /// Online game modes save and roll back on their own and must not run the local test
        /// </summary>
        protected virtual bool AllowsRollbackTest => true;

        private bool IsRollbackTestEnabled() => AllowsRollbackTest && EHCheatComponent.RollbackTestEnabled;

        private void RunRollbackTestFrame()
        {
            using ProfilerMarker.AutoScope MarkerScope = RollbackTestMarker.Auto();
            GameSerializationManager.CostReport.IsEnabled = EHCheatComponent.RollbackCostReport;
            GameSerializationManager.CostReport.SavesPerReport = EHCheatComponent.RollbackCostReportSaves;
            if (!GameState.IsRoundRunning())
            {
                return;
            }

            int Frame = GameState.r_CurrentFrame;
            int RollbackFrames = Mathf.Clamp(EHCheatComponent.RollbackTestFrames, 1, EHGameSerializationManager.MaxRollbackFrames - 1);
            int Interval = Mathf.Max(1, EHCheatComponent.RollbackTestInterval);
            int TargetFrame = Frame - RollbackFrames;

            if (++RollbackTestFrameCounter % Interval == 0 && TargetFrame >= GameState.r_RoundStartFrame)
            {
                if (!GameSerializationManager.HasSavedStateAtFrame(TargetFrame))
                {
                    ++RollbackTestsSkipped;
                }
                else
                {
                    RunRollbackTest(Frame, TargetFrame);
                }
            }

            // Save the state before this frame is simulated, the same way the online mode does
            GameSerializationManager.SaveGameState();
            EHDebugUI.Instance?.PrintMessage($"Rollback test ({RollbackFrames}f): {RollbackTestsPassed} passed, " +
                                             $"{RollbackTestsFailed} failed, {RollbackTestsSkipped} skipped");
        }

        private void RunRollbackTest(int Frame, int TargetFrame)
        {
            EHStateSnapshot StateBefore = GameSerializationManager.CaptureCurrentState();
            int TickBefore = GameState.r_SimulationTick;

            // Copy the original saves of the frames we are about to replay. The replay saves over them (save slots are
            // reused), so if the test fails we can compare the two timelines frame by frame and report where they
            // first split.
            Dictionary<int, EHStateSnapshot> OriginalSaves = new Dictionary<int, EHStateSnapshot>();
            for (int f = TargetFrame + 1; f < Frame; ++f)
            {
                EHStateSnapshot Save = GameSerializationManager.PeekSavedStateAtFrame(f);
                if (Save != null) OriginalSaves[f] = Save.CloneForDebug();
            }

            if (!RollbackAndReplay(TargetFrame))
            {
                ++RollbackTestsSkipped;
                return;
            }

            EHStateSnapshot StateAfter = GameSerializationManager.CaptureCurrentState();
            string Mismatches = FindStateMismatches(StateBefore, StateAfter);
            if (GameState.r_SimulationTick != TickBefore)
            {
                Mismatches = $"Simulation tick is {GameState.r_SimulationTick} after the replay, expected {TickBefore}\n" + Mismatches;
            }

            if (string.IsNullOrEmpty(Mismatches))
            {
                ++RollbackTestsPassed;
                return;
            }

            ++RollbackTestsFailed;
            int FirstDifferentFrame = -1;
            string FirstDifference = null;
            for (int f = TargetFrame + 1; f < Frame && FirstDifferentFrame < 0; ++f)
            {
                EHStateSnapshot ReplayedSave = GameSerializationManager.PeekSavedStateAtFrame(f);
                if (ReplayedSave == null || !OriginalSaves.TryGetValue(f, out EHStateSnapshot OriginalSave)) continue;
                string Difference = FindStateMismatches(OriginalSave, ReplayedSave);
                if (string.IsNullOrEmpty(Difference)) continue;
                FirstDifferentFrame = f;
                FirstDifference = Difference;
            }
            string FirstDifferenceReport = FirstDifferentFrame >= 0
                ? $"\nThe replay first went differently while simulating frame {FirstDifferentFrame - 1} " +
                  $"(the state at the start of frame {FirstDifferentFrame} differs from the original):\n{FirstDifference}"
                : $"\nEvery replayed frame matched its original save, so the difference comes from simulating frame {Frame - 1}.";
            Debug.LogError($"[Rollback Test] State changed after rolling back from frame {Frame} to frame {TargetFrame} " +
                           $"and replaying. Either this state is not saved/restored, or it is changed by something " +
                           $"outside the game tick.\n{Mismatches}{FirstDifferenceReport}");
            if (EHCheatComponent.RollbackTestBreakOnFailure)
            {
                Debug.Break();
            }
        }

        private const int MaxMismatchesToReport = 10;

        /// <summary>
        /// Lists the serializables whose saved bytes differ, and the fields named in their WriteState that changed.
        /// </summary>
        private string FindStateMismatches(EHStateSnapshot Before, EHStateSnapshot After)
        {
            System.Text.StringBuilder Report = new System.Text.StringBuilder();
            if (Before.Count != After.Count)
            {
                Report.AppendLine($"Number of serializables changed: {Before.Count} before, {After.Count} after");
            }

            int Reported = 0;
            int Count = Mathf.Min(Before.Count, After.Count);
            for (int i = 0; i < Count && Reported < MaxMismatchesToReport; ++i)
            {
                if (GameSerializationManager.IsIgnoredByRollbackTest(i)) continue;

                if (Before.ObjectEquals(i, After)) continue;
                ++Reported;
                Report.Append(" - ").Append(GameSerializationManager.DescribeSerializable(i)).Append(": ")
                    .AppendLine(Before.DescribeDifference(i, After));
            }
            return Report.ToString();
        }
        #endregion rollback test

        protected void TickGameFrame()
        {
            GameState.AdvanceSimulationTick();
            switch (GameState.r_MatchState)
            {
                case EHGameState.EMatchState.PreGame:
                    UpdateGameFrame();
                    if (FramesPassed++ >= PregameFrameCount)
                    {
                        GameState.SetMatchState(EHGameState.EMatchState.Intro);
                    }
                    break;
                case EHGameState.EMatchState.Intro:
                    UpdateGameFrame();
                    if (FramesPassed++ >= IntroFrameCount)
                    {
                        GameState.SetMatchState(EHGameState.EMatchState.RoundStart);
                    }
                    break;
                case EHGameState.EMatchState.RoundStart:
                    // The characters are held until the fight starts, but inputs already count
                    if (!IsResimulating) UpdateControllerInputs();
                    else UpdateReplayedControllerInputs();
                    UpdateGameFrame();
                    if (FramesPassed++ >= RoundStartFrameCount)
                    {
                        GameState.SetMatchState(EHGameState.EMatchState.InMatch);
                    }
                    break;
                case EHGameState.EMatchState.EndRound:
                    if (FramesPassed % 2 == 0)
                        UpdateGameFrame();
                    if (FramesPassed++ >= EndRoundFrameCount)
                    {
                        GameState.SetMatchState(EHGameState.EMatchState.EndRoundTransition);
                    }
                    break;
                case EHGameState.EMatchState.EndRoundTransition:
                    if (FramesPassed % 2 == 0)
                        UpdateGameFrame();
                    if (FramesPassed++ >= EndRoundTransitionFrameCount)
                    {
                        GameState.SetMatchState(EHGameState.EMatchState.RoundStart);
                    }

                    if (FramesPassed == EndRoundFrameCount / 2)
                    {
                        ResetGameForRound();
                    }
                    break;
                case EHGameState.EMatchState.EndMatch:
                    if (FramesPassed % 3 == 0)
                        UpdateGameFrame();
                    if (FramesPassed++ >= EndMatchFrameCount)
                    {
                        GameState.SetMatchState(EHGameState.EMatchState.EndWinPose);
                    }
                    break;
                case EHGameState.EMatchState.EndWinPose:
                    UpdateGameFrame();
                    if (FramesPassed++ >= EndMatchWinPoseFrameCount)
                    {
                        GameState.SetMatchState(UsesEndMatchMenu() ? EHGameState.EMatchState.VictoryScreen
                            : EHGameState.EMatchState.EndMatchTransition);
                    }
                    break;
                case EHGameState.EMatchState.InMatch:
                    // Device inputs for replayed frames are already in the input history. Reading the hardware again
                    // would overwrite them with whatever is being held right now. Controllers driven by the game
                    // itself (training dummy) produce their inputs as part of the simulation, so those run again.
                    if (!IsResimulating) UpdateControllerInputs();
                    else UpdateReplayedControllerInputs();
                    UpdateGameFrame();
                    if (GameState.r_MatchState != EHGameState.EMatchState.InMatch)
                    {
                        // A KO ended the round during this frame. It was played, so the next round starts after it
                        GameState.AdvanceFrame();
                    }
                    else if (GameState.TicksRemaining <= 0)
                    {
                        OnRoundEnded();
                    }
                    break;
                case EHGameState.EMatchState.EndMatchTransition:
                    UpdateGameFrame();
                    if (FramesPassed++ >= EndMatchTransitionFrameCount)
                    {
                        ReturnToLobbyAfterMatchEnd();
                    }
                    break;
                case EHGameState.EMatchState.VictoryScreen:
                    // The end of match menu decides when to leave (EHEndMatchScene)
                    UpdateGameFrame();
                    break;
                case EHGameState.EMatchState.GamePaused:
                    break;
            }
        }

        public virtual void ReturnToLobbyAfterMatchEnd()
        {
            EHGameInstance.Instance.LoadLevel(CharacterSelectReturnToScene);
            gameObject.SetActive(false); // Don't allow to update after beginning transitions
        }

        /// <summary>
        /// Starts the same match again: same characters, colors and stage
        /// </summary>
        public void Rematch()
        {
            EHGameInstance GameInstance = EHGameInstance.Instance;
            EHGameModeDataRow GameModeData = GameInstance.DataTableManager.GetGameModeSceneFromId(GameInstance.GameConfig.GameModeType);
            EHWorldDataRow Stage = GameInstance.DataTableManager.GetWorldDataById(GameInstance.GameConfig.WorldId);
            if (GameModeData == null || Stage == null)
            {
                // Only when a match scene was opened directly in the editor, where no stage was picked
                Debug.LogWarning("Can't rematch, the match wasn't started from the menus. Going to character select instead");
                ReturnToLobbyAfterMatchEnd();
                return;
            }
            GameInstance.LoadLevel(GameModeData.GameSceneToLoad, Stage.SceneToLoad);
            gameObject.SetActive(false); // Don't allow to update after beginning transitions
        }

        protected virtual void InitializeInputDelay()
        {
            EHBaseController.InputButtonDelay = EHBaseController.DefaultInputButtonDelay;
        }

        protected virtual void UpdateControllerInputs()
        {
            UpdateControllerInputs_Internal();
        }

        protected virtual void UpdateReplayedControllerInputs()
        {
            foreach (EHBaseController Controller in GameState.PlayerControllers)
            {
                if (Controller.IsSimulationDriven)
                {
                    Controller.TickInput();
                }
            }
        }

        public virtual void UpdateGameFrame()
        {
            foreach (FTickableWrapper Tickable in TickableActorList)
            {
                if (Tickable.Tickable.BaseBehaviour.isActiveAndEnabled)
                {
                    Tickable.Tickable.Tick();
                }
            }
        
            EHGameInstance.Instance.PhysicsManager.TickManager();
            EHGameInstance.Instance.HitboxManager.TickManager();
            EHGameInstance.Instance.GameState.TickGameState();
            MainGameCamera.TickCamera();
            EHGameInstance.Instance.GameHUD.TickHUD();
            AddPendingTickableComponents();
        }

        protected void UpdateControllerInputs_Internal()
        {
            foreach (EHBaseController Controller in GameState.PlayerControllers)
            {
                if (GameState.AreCharactersHeld() && !Controller.TakesInputDuringCountdown()) continue;
                Controller.TickInput();
            }
        }

        private void AddPendingTickableComponents()
        {
            if (PendingTickableActorList.Count <= 0)
            {
                return;
            }
            foreach (FTickableWrapper PendingTickable in PendingTickableActorList)
            {
                FTickableWrapper Tickable = PendingTickable;
                Tickable.TickAdded = GameState.r_SimulationTick;
                TickableActorList.Add(Tickable);
            }

            PendingTickableActorList.Clear();
        }
        #endregion monobehaviour methods

        public override void InitializeGameMode(FWorldSettings WorldSettings)
        {
            base.InitializeGameMode(WorldSettings);
            InitializeInputDelay();
            LoadFromMatchConfig(EHGameInstance.Instance.GameConfig, WorldSettings);
        
            GameState.OnCurrentGameStateChanged += OnMatchStateChanged;
            gameModeStateHolder = new GameModeStateHolder();
            // REMOVE THIS FOR BUILDS
            // Debug_GameSerializationManager.Initialize();
        }
    
        /// <summary>
        /// 
        /// </summary>
        /// <param name="gameConfig"></param>
        protected virtual void LoadFromMatchConfig(EHMatchConfig gameConfig, FWorldSettings WorldSettings)
        {
            GameWorldSettings = FindObjectOfType<EHGameWorld>();
            FSpawnPointData SpawnData = GetSpawnPointData();
            EHCameraSpawnPoint CameraSpawnPoint = SpawnData.CameraSpawnPoint;
        
            int index = 0;
            foreach (FPlayerMatchConfig PlayerConfig in gameConfig.PlayerConfigs)
            {
                if (PlayerConfig.CharacterController != null)
                {
                    EHSpawnPoint CharacterSpawnPoint = SpawnData.CharacterSpawnPoints[index];
                    EHBaseController Controller = InstantiateObject(PlayerConfig.CharacterController, CharacterSpawnPoint.transform.position);
                    EHCharacterData CharacterData = EHGameInstance.Instance.DataTableManager.GetCharacterDataById(PlayerConfig.CharacterId);
                    if (CharacterData == null)
                    {
                        Debug.LogError("Could not find " + PlayerConfig.CharacterId + " in our DataTable");
                    }
                    EHPlayableCharacter Character = InstantiateObject(CharacterData.CharacterToLoad, Controller.transform.position);
                    EHPlayerState PlayerState = InstantiateObject(WorldSettings.PlayerState, Vector2.zero);
                    Controller.PlayerState = PlayerState;
                    PlayerState.OwningController = Controller;
                    Character.PossessCharacter(Controller);
                    Character.ActorStateMachine.SetDrawOrder(PlayerConfig.PlayerId == 0 ? EDrawOrder.TopCharacter : EDrawOrder.BottomCharacter);
                    Character.CharacterDamageComponent.r_OnHealthUpdatedEvent += OnCharacterHealthUpdate;
                    Character.MovementComponent.r_IsFacingLeft = CharacterSpawnPoint.IsFacingLeft;
                    Character.CharacterPalette.AssignColorPalette(CharacterData.Id, PlayerConfig.ColorPalette);
                    PlayerState.Initialize();
                    EHGameInstance.Instance.GameState.AddPlayerController(Controller);
                }
                ++index;
            }
            // Assign our camera object so we can tick it last.
            MainGameCamera = InstantiateObject(CameraSpawnPoint.CameraTypeToSpawn, CameraSpawnPoint.transform.position);
            // The spawn pool lives on the GameWorldManager prefab, which EHGameInstance creates through
            // InstantiateObject, so it is normally registered already. Registering it twice saved it twice.
            if (EHGameInstance.Instance.SpawnPoolManager.SimId < 0)
            {
                AddSerializable(EHGameInstance.Instance.SpawnPoolManager);
            }
            PrewarmSpawnPool();
            AddSerializable(this);
            AddSerializable(GameState);
            AddSerializable(EHGameInstance.Instance.HitboxManager);
            AddSerializable(EHGameInstance.Instance.PhysicsManager);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Debug.Log($"[Rollback] {GameSerializationManager.DebugSerializedObjectCount()} serializables registered at match start");
#endif
            StartIntro();
        }

        // How many of each shared hit effect to create up front. Both players can be in hitstun/knockback/hitfreeze at once
        private const int DefaultEffectPrewarmCount = 4;

        /// <summary>
        /// Creates pooled objects/effects up front so nothing is instantiated mid-match. Objects created mid-match
        /// work with rollback (they are destroyed and recreated), but it is slower and allocates during gameplay.
        /// </summary>
        private void PrewarmSpawnPool()
        {
            EHSpawnPoolManager SpawnPool = EHGameInstance.Instance.SpawnPoolManager;
            SpawnPool.PrewarmEffect(DefaultKnockbackEffect, DefaultEffectPrewarmCount);
            SpawnPool.PrewarmEffect(DefaultHitstunEffect, DefaultEffectPrewarmCount);
            SpawnPool.PrewarmEffect(DefaultHitFreezEffect, DefaultEffectPrewarmCount);
            foreach (EHBaseController Controller in GameState.PlayerControllers)
            {
                Controller.PossessedCharacter?.PrewarmSpawnPool(SpawnPool);
            }
        }

        private const string PauseMenuSceneName = "PauseMenu";
        private const string EndMatchSceneName = "EndMatch";

        public virtual void PauseGame(int PlayerNum)
        {
            switch (EHGameInstance.Instance.GameState.r_MatchState)
            {
                case EHGameState.EMatchState.InMatch:
                    EHGameInstance.Instance.GameState.SetMatchState(EHGameState.EMatchState.GamePaused);
                    EHGameInstance.Instance.GameHUD.PushScene(PauseMenuSceneName);
                    ((EHPauseScreen)EHGameInstance.Instance.GameHUD.ActiveScene).AssignPlayerControllerFromPlayerNum(PlayerNum);
                    return;
                case EHGameState.EMatchState.GamePaused:
                    if (!(EHGameInstance.Instance.GameHUD.ActiveScene is EHPauseScreen)) return;
                    EHGameInstance.Instance.GameState.SetMatchState(EHGameState.EMatchState.InMatch);
                    EHGameInstance.Instance.GameHUD.PopScene(PauseMenuSceneName);
                    return;
            }
        }

        public virtual void TrainingResetMatch()
        {
            ResetGameForRound();
        }

        /// <summary>
        /// Rollback helper. Destroys every actor, effect and tickable that was created after the given simulation tick,
        /// so the scene only contains objects that existed when that tick's state was saved.
        /// Call this together with EHGameSerializationManager.LoadGameStateAtFrame, which unregisters their serializables.
        /// </summary>
        protected void RemoveObjectsCreatedAfterTick(int Tick)
        {
            HashSet<GameObject> DestroyedObjects = new HashSet<GameObject>();
            // Actors are added in creation order, so we can stop at the first actor that is old enough
            for (int i = ActiveActors.Count - 1; i >= 0; --i)
            {
                EHActor Actor = ActiveActors[i];
                if (Actor != null && Actor.TickCreated <= Tick)
                {
                    break;
                }

                ActiveActors.RemoveAt(i);
                if (Actor == null) continue;
                DestroyedObjects.Add(Actor.gameObject);
                // Destroy is delayed until the end of the frame. Deactivate now so the object stops affecting the
                // frames we are about to re-simulate.
                Actor.gameObject.SetActive(false);
                Destroy(Actor.gameObject);
            }

            bool IsDestroyed(FTickableWrapper Wrapper) => Wrapper.Tickable.BaseBehaviour == null ||
                                                          DestroyedObjects.Contains(Wrapper.Tickable.BaseBehaviour.gameObject);

            // Tickables that joined the tick list after the save. If they were registered before the save they were
            // still waiting in the pending list at that point, so put them back there (in their original order).
            // Otherwise they belong to objects that didn't exist yet.
            List<FTickableWrapper> BackToPending = new List<FTickableWrapper>();
            for (int i = TickableActorList.Count - 1; i >= 0; --i)
            {
                FTickableWrapper Tickable = TickableActorList[i];
                if (Tickable.TickAdded <= Tick)
                {
                    break;
                }
                TickableActorList.RemoveAt(i);
                if (Tickable.TickRequested <= Tick && !IsDestroyed(Tickable))
                {
                    BackToPending.Insert(0, Tickable);
                }
            }

            PendingTickableActorList.RemoveAll(Tickable => Tickable.TickRequested > Tick || IsDestroyed(Tickable));
            PendingTickableActorList.InsertRange(0, BackToPending);

            EHGameInstance.Instance.SpawnPoolManager.DestroyEffectsCreatedAfterTick(Tick);
        }

        #region override methods

        public override T InstantiateObject<T>(T Actor, FVector2 Position)
        {
            T NewObject = base.InstantiateObject(Actor, Position);
            if (NewObject is EHActor NewActor)
            {
                ActiveActors.Add(NewActor);
            }
            foreach (ITickable TickComponent in NewObject.GetComponentsInChildren<ITickable>())
            {
                PendingTickableActorList.Add(new FTickableWrapper()
                {
                    TickRequested = GameState.r_SimulationTick,
                    Tickable = TickComponent,
                });
            }

            foreach (ISerializable Serializable in NewObject.GetComponentsInChildren<ISerializable>())
            {
                AddSerializable(Serializable);
            }

            return NewObject;
        }

        public List<EHActor> GetAllSpawnedActors()
        {
            List<EHActor> ActorList = new List<EHActor>();
            foreach (FTickableWrapper TickableActor in TickableActorList)
            {
                if (TickableActor.Tickable.BaseBehaviour is EHActor)
                {
                    ActorList.Add((EHActor) TickableActor.Tickable.BaseBehaviour);
                }
            }

            return ActorList;
        }
        #endregion override methods

        public virtual void StartIntro()
        {
            EHGameInstance.Instance.GameState.SetMatchState(EHCheatComponent.SkipMatchIntro ? EHGameState.EMatchState.InMatch 
                : EHGameState.EMatchState.PreGame);
        }

        #region debug methods

        // private void Update()
        // {
        //     if (Keyboard.current.qKey.wasPressedThisFrame)
        //     {
        //         SaveGameState();
        //     }
        //
        //     if (Keyboard.current.eKey.wasPressedThisFrame)
        //     {
        //         ReloadGameState();
        //     }
        // }

        // REMOVE THIS LATER. SHOULD ONLY BE IN NETWORKED GAME MODE
        // private EmptyHouseGames.ProjectHolo.Network.EHGameSerializationManager Debug_GameSerializationManager = new EmptyHouseGames.ProjectHolo.Network.EHGameSerializationManager();
        // private int LastSavedFrame;
        // private void SaveGameState()
        // {
        //     LastSavedFrame = GameState.r_CurrentFrame;
        //     Debug_GameSerializationManager.SaveGameState();
        //     EHDebugUI.Instance.PrintMessage("Game Saved", 3);
        // }
        //
        // private void ReloadGameState()
        // {
        //     DeleteActorsFromFrame(LastSavedFrame);
        //     DeleteTickableComponentsFromFrame(LastSavedFrame);
        //     Debug_GameSerializationManager.ReloadSavedGameStateAtFrame(LastSavedFrame);
        //     SaveGameState();
        // }
        #endregion debug methods

        private void OnMatchStateChanged(EHGameState.EMatchState MatchState, EHGameState.EMatchState OldState)
        {
            FramesPassed = 0;
            bool IsNewRound = MatchState == EHGameState.EMatchState.RoundStart ||
                              // The countdown was skipped
                              (MatchState == EHGameState.EMatchState.InMatch &&
                               OldState != EHGameState.EMatchState.RoundStart &&
                               OldState != EHGameState.EMatchState.GamePaused);
            if (IsNewRound)
            {
                // We can't roll back into the previous round
                GameSerializationManager.ClearAllSavedStates();
            }
            switch (MatchState)
            {
                case EHGameState.EMatchState.EndWinPose:
                    foreach (EHBaseController Controller in GameState.PlayerControllers)
                    {
                        if (Controller.PlayerState.r_RoundsWon >= GameState.TotalRoundsToWin)
                        {
                            // Since this only ever happens once per match, we will hardcode
                            Controller.PossessedCharacter.OnCharacterWin();
                        }
                    }
                    return;
                case EHGameState.EMatchState.VictoryScreen:
                    EHGameInstance.Instance.GameHUD.PushScene(EndMatchSceneName);
                    return;
            }
        }

        /// <summary>
        /// True if a finished match in this mode waits at the end of match menu. Otherwise it leaves by itself
        /// </summary>
        protected virtual bool UsesEndMatchMenu() => true;

        public virtual bool IsOnlineMatch() => false;

        /// <summary>
        /// Saves the match to a new replay file. Call it once the match is over
        /// </summary>
        /// <returns>False if it couldn't be saved, with the reason logged</returns>
        public bool SaveReplay()
        {
            try
            {
                EHReplayData Replay = EHReplayData.CreateFromMatch(EHGameInstance.Instance.GameConfig, GameState);
                if (Replay == null) return false;
                Replay.Save(Replay.GetNewFilePath());
                return true;
            }
            catch (System.Exception Error) when (Error is System.IO.IOException || Error is System.UnauthorizedAccessException)
            {
                Debug.LogError($"Could not save the replay: {Error.Message}");
                return false;
            }
        }

        public void ResetGameForRound(bool IgnoreResetGameState = false)
        {
            FSpawnPointData SpawnData = GetSpawnPointData();
            MainGameCamera.r_Position = SpawnData.CameraSpawnPoint.transform.position;
            if (!IgnoreResetGameState) GameState.ResetForRound();
            else GameState.OnResetRound?.Invoke();
            for (int i = 0; i < GameState.PlayerControllers.Count; ++i)
            {
                EHPlayableCharacter Character = GameState.PlayerControllers[i].PossessedCharacter;
                Character.ResetPlayerCharacter();
                EHSpawnPoint spawnPoint = SpawnData.CharacterSpawnPoints[i];
                Character.r_Position = spawnPoint.transform.position;
                Character.MovementComponent.SetIsFacingLeft(spawnPoint.IsFacingLeft);
            }
        }

        protected virtual FSpawnPointData GetSpawnPointData()
        {
            return GameWorldSettings.GetSpawnPointDataByRegion();
        }

        private void OnCharacterHealthUpdate(FHitData HitData)
        {
            if (GameState.r_MatchState != EHGameState.EMatchState.InMatch) return;
            for (int i = 0; i < GameState.PlayerControllers.Count; ++i)
            {
                if (GameState.PlayerControllers[i].PossessedCharacter.CharacterDamageComponent.r_Health <= 0)
                {
                    OnRoundEnded();
                    return;
                }
            }
        }

        private void OnRoundEnded()
        {
            if (!CanEndRound())
            {
                WasRoundEndBlocked = true;
                return;
            }

            EHPlayerState PlayerState1 = GameState.GetPlayerControllerByIndex(0).PlayerState;
            EHPlayerState PlayerState2 = GameState.GetPlayerControllerByIndex(1).PlayerState;
            EHPlayableCharacter Character1 = GameState.GetPlayerControllerByIndex(0).PossessedCharacter;
            EHPlayableCharacter Character2 = GameState.GetPlayerControllerByIndex(1).PossessedCharacter;
            int HealthPlayer1 = Character1.GetHealth();
            int HealthPlayer2 = Character2.GetHealth();
        
            if (HealthPlayer1 > HealthPlayer2) PlayerState1.IncrementPlayerWonRound();
            else if (HealthPlayer2 > HealthPlayer1) PlayerState2.IncrementPlayerWonRound();
            else
            {
                PlayerState1.IncrementPlayerWonRound();
                PlayerState2.IncrementPlayerWonRound();
            }
        
            GameState.IncrementTotalRounds();
            foreach (EHBaseController Controller in GameState.PlayerControllers)
            {
                if (Controller.PlayerState.r_RoundsWon >= GameState.TotalRoundsToWin)
                {
                    GameState.SetMatchState(EHGameState.EMatchState.EndMatch);
                    return;
                }
            }
            GameState.SetMatchState(EHGameState.EMatchState.EndRound);
        }

        public virtual void AddSerializable(ISerializable Serializable)
        {
            GameSerializationManager.AddSerializable(GameState.r_SimulationTick, Serializable);
        }

        public void WriteState(EHStateWriter Writer)
        {
            Writer.Write(gameModeStateHolder.FramesPassed, "FramesPassed");
        }

        public void ReadState(EHStateReader Reader)
        {
            gameModeStateHolder.FramesPassed = Reader.ReadInt();
        }
    }

    public enum EGameModeType
    {
        None,
        Local,
        Training,
        Networked,
        Replay,
    }

    /// <summary>
    /// Game config should contain all the information about the match the player is going to enter
    /// </summary>
    [System.Serializable]
    public class EHMatchConfig
    {
        public EGameModeType GameModeType = EGameModeType.None;
        // Id for the background world that will be loaded in
        public string WorldId;
        // Number of rounds for a player to win
        public int WinRounds;
        // Player configs will determine the characters being played
        public FPlayerMatchConfig[] PlayerConfigs = new FPlayerMatchConfig[2];
        // Seed that will be used to generate random values during the match. Should be determined by the host
        public int MatchRandomSeed;
    }

// Contains all the information for a player entering a match
    [System.Serializable]
    public struct FPlayerMatchConfig
    {
        // The associated controller for a give player. Player, AI, Networked controller will be set here
        public EHBaseController CharacterController;
        // The player id or the player index. Player 1 will be 1, player 2 will be 2 etc.
        public byte PlayerId;
        // The string character id for the chosen character the player will use in the match=
        public string CharacterId;
        // The player's selected color palette
        public byte ColorPalette;

        public override string ToString()
        {
            return $"PlayerId: {PlayerId} Character Id: {CharacterId} Color Palette: {ColorPalette} CharacterController: {CharacterController.ToString()}";
        }
    }
}