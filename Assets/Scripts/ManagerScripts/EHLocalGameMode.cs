using System.Collections.Generic;
using UnityEngine;


using EmptyHouseGames.ProjectHolo.Core;
using EmptyHouseGames.ProjectHolo.Animation;
using EmptyHouseGames.ProjectHolo.Camera;
using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.Controllers;
using EmptyHouseGames.ProjectHolo.DataTables;
using EmptyHouseGames.ProjectHolo.Debugging;
using EmptyHouseGames.ProjectHolo.GameplayEffects;
using EmptyHouseGames.ProjectHolo.PlayerState;
using EmptyHouseGames.ProjectHolo.UI.Game;
using EmptyHouseGames.ProjectHolo.UI.HUD;
using EmptyHouseGames.ProjectHolo.World;
using UnityEngine.Serialization;

namespace EmptyHouseGames.ProjectHolo.Managers
{
    public class EHLocalGameMode : EHBaseGameMode, ISerializable
    {
        private class GameModeStateHolder : EHStateHolder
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
            public int FrameAdded;
            public ITickable Tickable;
        }
        public EHFollowCamera MainGameCamera { get; private set; }
        // A list of all our tickable actors in the game
        private List<FTickableWrapper> TickableActorList = new List<FTickableWrapper>();
        private List<ITickable> PendingTickableActorList = new List<ITickable>();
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
#if UNITY_ANDROID
        Application.targetFrameRate = 60;
#endif
            // Need to set up default scriptable objects for the spawn pool. May move this later
            DefaultKnockbackEffect = ScriptableObject.CreateInstance<EHKnockbackEffect>();
            DefaultKnockbackEffect.name = "KnockbackEffect";
            DefaultHitstunEffect = ScriptableObject.CreateInstance<EHHitstunEffect>();
            DefaultHitstunEffect.name = "HitstunEffect";
            DefaultHitFreezEffect = ScriptableObject.CreateInstance<EHHitFreezeEffect>();
            DefaultHitFreezEffect.name = "HitFreezeEffect";
        }

        protected override void Update()
        {
            base.Update();
            // EHDebugUI.Instance.PrintMessage($"Tickable Actor List: {TickableActorList.Count}");
            // EHDebugUI.Instance.PrintMessage($"Serialized Object List: {Debug_GameSerializationManager.DebugSerializedObjectCount()}");
            // EHDebugUI.Instance.PrintMessage($"Frame: {GameState.r_CurrentFrame}");
            TickGameFrame();
        }

        protected void TickGameFrame()
        {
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
                        GameState.SetMatchState(EHGameState.EMatchState.EndMatchTransition);
                    }
                    break;
                case EHGameState.EMatchState.InMatch:
                    UpdateControllerInputs();
                    UpdateGameFrame();
                    if (GameState.TicksRemaining <= 0)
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
                case EHGameState.EMatchState.GamePaused:
                    break;
            }
        }

        public virtual void ReturnToLobbyAfterMatchEnd()
        {
            EHGameInstance.Instance.LoadLevel(CharacterSelectReturnToScene);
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
                Controller.TickInput();
            }
        }

        private void AddPendingTickableComponents()
        {
            if (PendingTickableActorList.Count <= 0)
            {
                return;
            }
            foreach (ITickable Tickable in PendingTickableActorList)
            {
                TickableActorList.Add(new FTickableWrapper()
                {
                    FrameAdded = GameState.r_CurrentFrame,
                    Tickable =  Tickable
                });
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
            AddSerializable(EHGameInstance.Instance.SpawnPoolManager);
            EHGameInstance.Instance.SpawnPoolManager.InitializeSpawnPool();
            AddSerializable(this);
            AddSerializable(GameState);
            AddSerializable(EHGameInstance.Instance.HitboxManager);
            AddSerializable(EHGameInstance.Instance.PhysicsManager);
            StartIntro();
        }

        private const string PauseMenuSceneName = "PauseMenu";

        public virtual void PauseGame(int PlayerNum)
        {
            switch (EHGameInstance.Instance.GameState.r_MatchState)
            {
                case EHGameState.EMatchState.InMatch:
                    EHGameInstance.Instance.GameState.SetMatchState(EHGameState.EMatchState.GamePaused, false);
                    EHGameInstance.Instance.GameHUD.PushScene(PauseMenuSceneName);
                    ((EHPauseScreen)EHGameInstance.Instance.GameHUD.ActiveScene).AssignPlayerControllerFromPlayerNum(PlayerNum);
                    return;
                case EHGameState.EMatchState.GamePaused:
                    if (!(EHGameInstance.Instance.GameHUD.ActiveScene is EHPauseScreen)) return;
                    EHGameInstance.Instance.GameState.SetMatchState(EHGameState.EMatchState.InMatch, false);
                    EHGameInstance.Instance.GameHUD.PopScene(PauseMenuSceneName);
                    return;
            }
        }

        public virtual void TrainingResetMatch()
        {
            ResetGameForRound();
        }

        private void DeleteTickableComponentsFromFrame(int FrameToReturn)
        {
            for (int i = TickableActorList.Count - 1; i >= 0; --i)
            {
                if (TickableActorList[i].FrameAdded >= FrameToReturn)
                {
                    TickableActorList.RemoveAt(i);
                }
                else
                {
                    return;
                }
            }
        }

        private void DeleteActorsFromFrame(int FrameToReturn)
        {
            for (int i = ActiveActors.Count - 1; i >= 0; --i)
            {
                if (ActiveActors[i].FrameCreated >= FrameToReturn)
                {
                    Destroy(ActiveActors[i].gameObject);
                    ActiveActors.RemoveAt(i);
                }
                else
                {
                    return;
                }
            }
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
                PendingTickableActorList.Add(TickComponent);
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
                EHGameHUD GameHUD = (EHGameHUD)EHGameInstance.Instance.GameHUD;
                GameHUD.GetCinematicUI().SetState(EHCinematicUI.ECinematicState.None);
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
                if (GameState.PlayerControllers[i].PossessedCharacter.CharacterDamageComponent.r_Health < 0)
                {
                    OnRoundEnded();
                }
            }
        }

        private void OnRoundEnded()
        {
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
        }

        public EHStateHolder SaveStateHolder()
        {
            return gameModeStateHolder;
        }

        public void LoadStateHolder(EHStateHolder ReloadState)
        {
            gameModeStateHolder = ReloadState as GameModeStateHolder;
        }
    }

    public enum EGameModeType
    {
        None,
        Local,
        Training,
        Networked,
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