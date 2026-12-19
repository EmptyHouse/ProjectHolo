using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Events;
using UnityEngine.InputSystem;


using EmptyHouseGames.ProjectHolo.Core;
using EmptyHouseGames.ProjectHolo.Physics;
using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.Controllers;
using EmptyHouseGames.ProjectHolo.Hitbox;
using EmptyHouseGames.ProjectHolo.Network;
using EmptyHouseGames.ProjectHolo.PlayerState;
using EmptyHouseGames.ProjectHolo.SpecialFX;
using EmptyHouseGames.ProjectHolo.UI.HUD;
using EmptyHouseGames.ProjectHolo.UI.Shared;

namespace EmptyHouseGames.ProjectHolo.Managers
{
    [System.Serializable]
    public struct FGlobalGameData
    {
        public float CounterHitDamageScale;
        public int CounterHitFrameAdd;
        public int CounterFreezeFrames;
        public float BurstDamageScaleHit;
        public float BurstDamageScaleBlock;
    }

    /// <summary>
    /// Our game instance will be active during the entire lifetime of the game. If there are things that need to be persisted between various scenes, this is likely the place to do it
    /// </summary>
    public class EHGameInstance : MonoBehaviour
    {
        private static EHGameInstance instance;

        public static EHGameInstance Instance
        {
            get
            {
                // if (instance == null)
                // {
                //     instance = GameObject.FindObjectOfType<EHGameInstance>();
                // }
                return instance;
            }
        }

        private EHLocalizedManager LocalizedManager;
        [SerializeField] private EHMobileControllerOverlay MobileControllerOverlay;

        #region game instance events
        public UnityAction OnGameClosedEvent;
        public UnityAction OnWorldInitializedEvent;
        [SerializeField]
        private FWorldSettings WorldSettings;
        #endregion game instance events

        #region game config members
        [SerializeField] private FGlobalGameData globalGameData;
        public FGlobalGameData GlobalGameData => globalGameData;
    
        // NOTE: this will not be serialized in the final version. This is for testing.
        // A refernece to our game config when we enter a match. Tells us the character, stage, mode etc...
        public EHMatchConfig GameConfig;
        // Keeps track of the current state of the game
        public EHGameState GameState { get; private set; }
        // Performs various functions for the game. Can be swapped out between levels
        public EHBaseGameMode GameMode { get; private set; }
        // The hud of our game.
        public EHBaseHUD GameHUD { get; private set; }
        // The Spawnpool manager for this scene
        public EHSpawnPoolManager SpawnPoolManager { get; private set; }
        //
        public EHWorldTimeManager WorldTimeManager { get; private set; }
        // The physics manager of our game. If this is being used, be sure to call tick in your GameMode
        public EHPhysicsManager PhysicsManager { get; private set; } = new EHPhysicsManager();
        // The hitbox manager of our game, if this is being used, be sure to call tick  in you GameMode
        public EHHitboxManager HitboxManager { get; private set; } = new EHHitboxManager();
    
        #endregion game config members

        #region game managers
        // This manager scrip can be serialized in order to set up the appropriate Data tables needed for the game
        public EHDataTableManager DataTableManager = new EHDataTableManager();
        public EHLocalGameSaveManager GameSaveManager { get; private set; } = new EHLocalGameSaveManager();
        #endregion game managers

        #region scene loading members
        public float SceneLoadProgress { get; private set; }
        /// <summary>
        /// True from LoadLevel until the level and its background (stage) scene have both finished loading.
        /// The match scene activates, and starts rendering, before its stage scene has loaded.
        /// </summary>
        public bool IsLoadingLevel { get; private set; }
        private SceneField ActiveScene { get; set; }
        private List<SceneField> BackgroundScenes { get; set; }

        public InputDevice Player1InputDevice { get; set; }
        public InputDevice Player2InputDevice { get; set; }

        public EHControllerCollection ControllerCollection;

        [Header("Global Assets")] 
        public EHHitFX VisualFX;
        [SerializeField] private EHGameUserSettings GameUserSettings;
        #endregion scene loading members

        #region monobehaviour methods

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                instance.InitializeFromWorldSettings(ref WorldSettings);
                Destroy(this.gameObject);
                return;
            }
            instance = this;
            LocalizedManager = GetComponent<EHLocalizedManager>();
            LocalizedManager.LoadLanguage(ELocalizedLanguage.EN);
            GameUserSettings.LoadGameSettings();
            InitializeFromWorldSettings(ref WorldSettings);
            InitializeManagers();
            DontDestroyOnLoad(this.gameObject);
            InitializeControllerOrder();
            if (!Application.isEditor)
            {
                Cursor.visible = false;
            }
            if (MobileControllerOverlay)
                Instantiate(MobileControllerOverlay);
        }
    

        private void Start()
        {
            GameUserSettings.InitializeGameUserSettings();
        }

        private void OnDestroy()
        {
            if (this == instance)
            {
                NetworkCleanupOnDestroy();
            }
        }

        private void InitializeControllerOrder()
        {
            if (Gamepad.all.Count > 1)
            {
                Player1InputDevice = Gamepad.all[0];
                Player2InputDevice = Gamepad.all[1];
            }
            else if (Gamepad.all.Count > 0)
            {
                Player1InputDevice = Gamepad.all[0];
                Player2InputDevice = Keyboard.current;
            }
            else
            {
                Player1InputDevice = Keyboard.current;
            }
        }
    
        private void InitializeManagers()
        {
            DataTableManager.Initialize();
            GameSaveManager.Initialize();
        }

        private void OnApplicationQuit()
        {
            OnGameClosedEvent?.Invoke();
            GameUserSettings.SaveGameSettings();
        }
        #endregion monobehaviour methods

        public EHGameUserSettings GetGameUserSettings() => GameUserSettings;

        public void SetGameConfig(EHMatchConfig gameConfig)
        {
            this.GameConfig = gameConfig;
        }

        public void InitializeFromWorldSettings(ref FWorldSettings WorldSettings)
        {
            if (GameHUD)
            {
                Destroy(GameHUD.gameObject);
            }
            if (GameMode)
            {
                Destroy(GameMode.gameObject);
            }
            if (SpawnPoolManager)
            {
                Destroy(SpawnPoolManager.gameObject);
            }
            // The game ticks from FixedUpdate (see EHLocalGameMode), so this sets the tick rate. Rendering is not capped.
            // Reset on every scene load, so a mode that changed it (training slow motion) never leaks into the next scene.
            // The game mode is initialized below, after this, so it can still change it for its own scene.
            Time.fixedDeltaTime = EHTime.FixedDeltaTime;
            Time.timeScale = 1; // Replays change it for their playback speed
            // Iniitialialize all components to null, they may be left over from the previous scene
            GameHUD = null;
            GameMode = null;
            GameState = null;
            SpawnPoolManager = null;
            PhysicsManager = new EHPhysicsManager();
            HitboxManager = new EHHitboxManager();
            if (WorldSettings.GameState != null)
            {
                GameState = InstantiateObject(WorldSettings.GameState, FVector2.Zero);
            }
            if (WorldSettings.GameMode)
            {
                GameMode = InstantiateObject(WorldSettings.GameMode, FVector2.Zero);
            }
            if (WorldSettings.GameHUD)
            {
                GameHUD = InstantiateObject(WorldSettings.GameHUD, FVector2.Zero);
            }
            if (WorldSettings.GameWorldManager)
            {
                EHGameWorldManager GameWorldManager = InstantiateObject(WorldSettings.GameWorldManager, FVector2.Zero);
                SpawnPoolManager = GameWorldManager.SpawnPoolManager;
                WorldTimeManager = GameWorldManager.WorldTimeManager;
            }
            GameMode?.InitializeGameMode(WorldSettings);
            GameState?.InitializeGameState();
            GameHUD?.InitializeGameHUD(GameConfig);
            HitboxManager.Initialize();
            PhysicsManager.Initialize();
        
            OnWorldInitializedEvent?.Invoke();
        }

        // Load a new world
        public void LoadLevel(SceneField Scene, SceneField BackgroundScene = null)
        {
            StartCoroutine(AsyncLoadScene(Scene, BackgroundScene));
        }

        public void LoadBackgroundLevel(SceneField Scene)
        {
            // StartCoroutine(AsyncLoadScene(Scene, false));
        }

        public void UnloadAllCurrentScenes()
        {
            SceneManager.UnloadSceneAsync(ActiveScene.SceneName);
            foreach (SceneField BackgroundScene in BackgroundScenes)
            {
                SceneManager.UnloadSceneAsync(BackgroundScene);
            }
            ActiveScene = null;
            BackgroundScenes.Clear();
        }

        public void OnLoadLevelComplete(SceneField Scene)
        {
            Debug.Log(Scene.SceneName + " Completed Load");
        }

        /// <summary>
        /// True once every scene the current level needs is loaded, so it can be shown without parts popping in.
        /// Presentation only (screen fades): nothing in the simulation may depend on it.
        /// </summary>
        public bool IsSceneReadyToShow()
        {
            if (IsLoadingLevel) return false;
            for (int i = 0; i < SceneManager.sceneCount; ++i)
            {
                if (!SceneManager.GetSceneAt(i).isLoaded) return false;
            }
            return !GameMode || !GameMode.IsWaitingToRevealScene;
        }

        private IEnumerator AsyncLoadScene(SceneField Scene, SceneField BackgroundScene = null)
        {
            IsLoadingLevel = true;
            AsyncOperation LoadLevelTask = SceneManager.LoadSceneAsync(Scene.SceneName, LoadSceneMode.Single);
            while (!LoadLevelTask.isDone)
            {
                yield return null;
            }

            if (BackgroundScene != null)
            {
                AsyncOperation BackgroundLevelTask =
                    SceneManager.LoadSceneAsync(BackgroundScene.SceneName, LoadSceneMode.Additive);
                while (!BackgroundLevelTask.isDone)
                {
                    yield return null;
                }
            }
            IsLoadingLevel = false;
            //OnLoadLevelComplete(Scene);
        }

        public static T InstantiateObject<T>(T Actor, FVector2 Position) where T : MonoBehaviour
        {
            T NewActor = null;
            if (Instance.GameMode != null)
            {
                NewActor = Instance.GameMode.InstantiateObject<T>(Actor, Position);
            
            }
            else
            {
                NewActor = Instantiate<T>(Actor, Position, Quaternion.identity);
            }

            return NewActor;
        }

        public static T InstantiateActor<T>(T Actor, FVector2 Position, EHActor Owner = null) where T : EHActor
        {
            T NewActor = InstantiateObject(Actor, Position);
            NewActor.SetOwner(Owner);
            return NewActor;
        }

        public static InputDevice[] GetAllValidDevices()
        {
            List<InputDevice> AllValidInputDevices = new List<InputDevice>();
            foreach (InputDevice GamePadDevice in Gamepad.all)
            {
                AllValidInputDevices.Add(GamePadDevice);
            }

            if (Keyboard.current != null)
            {
                AllValidInputDevices.Add(Keyboard.current);
            }

            return AllValidInputDevices.ToArray();
        }

        public EHLocalizedManager GetLocalizedManager() => LocalizedManager;

        public InputDevice GetPlayerInputDeviceByIndex(int PlayerIndex) =>
            PlayerIndex == 1 ? Player2InputDevice : Player1InputDevice;

        public bool IsGameModeTypeSelected(EGameModeType GameModeType)
        {
            return GameConfig.GameModeType == GameModeType;
        }
    
        #region networking

        private void NetworkCleanupOnDestroy()
        {
            EHMatchmakingService.LeaveLobby();
        }
        #endregion 
    }

// The 
    [System.Serializable]
    public struct FWorldSettings
    {
        public EHBaseGameMode GameMode;
        public EHGameState GameState;
        public EHBaseHUD GameHUD;
        public EHGameWorldManager GameWorldManager;
        public EHPlayerState PlayerState;
    }
}