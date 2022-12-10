using System.Collections.Generic;
using UnityEngine;

using UnityEngine.InputSystem;

using EmptyHouseGames.ProjectHolo.Core;
using EmptyHouseGames.ProjectHolo;
using EmptyHouseGames.ProjectHolo.CharacterComponent;
using TMPro.SpriteAssetUtilities;

public class EHLocalGameMode : EHBaseGameMode
{
    #region debug 
    [SerializeField]
    protected EHMatchConfig DebugGameConfig = new EHMatchConfig();
    #endregion debug

    #region member variables
    public EHGameWorld GameWorldSettings { get; private set; }
    
    [Header("Match State Times")]
    [SerializeField]
    private int IntroFrameCount = 90;
    [SerializeField]
    private int RoundStartFrameCount = 60;

    private int FramesPassed = 0;
    #endregion member variables

    #region game managers
    public EHFollowCamera MainGameCamera { get; private set; }
    public EHHitboxManager HitboxManager { get; private set; }
    public EHSpawnPoolManager SpawnPool { get; private set; }
    // A list of all our tickable actors in the game
    private List<ITickable> TickableActorList = new List<ITickable>();
    private List<ITickable> PendingTickableActorList = new List<ITickable>();
    #endregion game managers

    #region monobehaviour methods
    // DEBUG-REMOVE LATER
#if UNITY_EDITOR
    private void Update()
    {
        
        if (Keyboard.current.rKey.wasPressedThisFrame)
        {
            SaveGameState();
        }
        if (Keyboard.current.tKey.wasPressedThisFrame)
        {
            ReloadGameState();
        }
    }
#endif


    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        switch (GameState.CurrentGameState)
        {
            case EHGameState.EMatchState.Intro:
                UpdateGameFrame();
                if (FramesPassed++ >= IntroFrameCount)
                {
                    GameState.SetMatchState(EHGameState.EMatchState.RoundStart);
                    FramesPassed = 0;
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
                UpdateGameFrame();
                break;
            case EHGameState.EMatchState.InMatch:
                UpdateControllerInputs();
                UpdateGameFrame();
                break;
            case EHGameState.EMatchState.GamePaused:
                break;
        }
    }

    public void UpdateGameFrame()
    {
        AddPendingTickableComponents();
        foreach (ITickable Tickable in TickableActorList)
        {
            if (Tickable.BaseBehaviour.isActiveAndEnabled)
            {
                Tickable.Tick();
            }
        }
        EHGameInstance.Instance.PhysicsManager.TickManager();
        EHGameInstance.Instance.HitboxManager.TickManager();
        EHGameInstance.Instance.GameHUD.TickHUD();
        EHGameInstance.Instance.GameState.TickGameState();
        MainGameCamera.TickCamera();
    }

    private void UpdateControllerInputs()
    {
        foreach (EHBaseController Controller in GameState.PlayerControllers)
        {
            Controller.TickInput();
        }
    }

    private void AddPendingTickableComponents()
    {
        foreach (ITickable Tickable in PendingTickableActorList)
        {
            TickableActorList.Add(Tickable);
        }
        if (PendingTickableActorList.Count > 0)
        {
            PendingTickableActorList.Clear();
        }
    }
    #endregion monobehaviour methods

    public override void InitializeGameMode()
    {
        LoadFromMatchConfig(EHGameInstance.Instance.GameConfig);
        // REMOVE THIS FOR BUILDS
        Debug_GameSerializationManager.Initialize();
    }
    
    /// <summary>
    /// 
    /// </summary>
    /// <param name="gameConfig"></param>
    private void LoadFromMatchConfig(EHMatchConfig gameConfig)
    {
        GameWorldSettings = FindObjectOfType<EHGameWorld>();
        EHSpawnPoint[] SpawnPoints = GameWorldSettings.CharacterSpawnPoints;
        EHCameraSpawnPoint CameraSpawnPoint = GameWorldSettings.CameraSpawnPoint;
        Dictionary<int, EHSpawnPoint> SpawnPointDictionary = new Dictionary<int, EHSpawnPoint>();
        List<EHBaseController> PlayerControllers = new List<EHBaseController>();
        foreach (EHSpawnPoint SpawnPoint in SpawnPoints)
        {
            SpawnPointDictionary.Add(SpawnPoint.PlayerControllerId, SpawnPoint);
        }
        foreach (FPlayerMatchConfig PlayerConfig in gameConfig.PlayerConfigs)
        {
            if (PlayerConfig.CharacterController != null)
            {
                EHSpawnPoint CharacterSpawnPoint = SpawnPointDictionary[PlayerConfig.PlayerId];
                EHBaseController Controller = InstantiateActor(PlayerConfig.CharacterController, CharacterSpawnPoint.transform.position);
                PlayerControllers.Add(Controller);
                EHGameInstance.Instance.GameState.AddPlayerController(Controller);
                EHCharacterData CharacterData = EHGameInstance.Instance.DataTableManager.GetCharacterDataById(PlayerConfig.CharacterId);
                if (CharacterData == null)
                {
                    Debug.LogError("Could not find " + PlayerConfig.CharacterId + " in our DataTable");
                }
                EHPlayableCharacter Character = InstantiateActor(CharacterData.CharacterToLoad, Controller.transform.position);
                Character.PossessCharacter(Controller);
                Character.GetComponent<EHCharacterAnimator>().SetDrawOrder(PlayerConfig.PlayerId == 0 ? EDrawLayer.TopCharacter : EDrawLayer.BottomCharacter);
                Character.GetComponent<EHMovementComponent>().r_IsFacingLeft = CharacterSpawnPoint.IsFacingLeft;
            }
        }
        // Assign our camera object so we can tick it last.
        MainGameCamera = InstantiateActor(CameraSpawnPoint.CameraTypeToSpawn, CameraSpawnPoint.transform.position);
    }

    public virtual void PauseGame()
    {
        switch (EHGameInstance.Instance.GameState.CurrentGameState)
        {
            case EHGameState.EMatchState.InMatch:
                EHGameInstance.Instance.GameState.SetMatchState(EHGameState.EMatchState.GamePaused);
                return;
            case EHGameState.EMatchState.GamePaused:
                EHGameInstance.Instance.GameState.SetMatchState(EHGameState.EMatchState.InMatch);
                return;
        }
    }

    #region override methods
    public override T InstantiateActor<T>(T Actor, FVector2 Position)
    {
        T NewActor =  base.InstantiateActor(Actor, Position);
        foreach (ITickable TickComponent in NewActor.GetComponentsInChildren<ITickable>())
        {
            PendingTickableActorList.Add(TickComponent);
        }

        // Debug... remove when done
        foreach (ISerializable Serializable in NewActor.GetComponentsInChildren<ISerializable>())
        {
            Debug_GameSerializationManager.AddSerializable(Serializable);
        }
        return NewActor;
    }
    #endregion override methods

    public virtual void StartIntro()
    {
        EHGameInstance.Instance.GameState.SetMatchState(EHGameState.EMatchState.Intro);
        
    }

    #region debug methods
    // REMOVE THIS LATER. SHOULD ONLY BE IN NETWORKED GAME MODE
    private EmptyHouseGames.ProjectHolo.Network.EHGameSerializationManager Debug_GameSerializationManager = new EmptyHouseGames.ProjectHolo.Network.EHGameSerializationManager();
    private void SaveGameState()
    {
        Debug_GameSerializationManager.ClearStatesAtFrame(EHGameInstance.Instance.GameState.CurrentFrame);
        Debug_GameSerializationManager.SaveGameState();
        EHDebugUI.Instance.PrintMessage("Game Saved", 3);
    }

    private void ReloadGameState()
    {
        Debug_GameSerializationManager.ReloadLastSavedGameState();
        SaveGameState();//
        EHDebugUI.Instance.PrintMessage("Game Reloaded", 3);
    }
    #endregion debug methods

    private void OnMatchStateChanged(EHGameState.EMatchState MatchState)
    {
        
    }
}

/// <summary>
/// Game config should contain all the information about the match the player is going to enter
/// </summary>
[System.Serializable]
public class EHMatchConfig
{
    // Id for the background world that will be loaded in
    public string WorldId;
    // Number of rounds for a player to win
    public int WinRounds;
    // Player configs will determine the characters being played
    public FPlayerMatchConfig[] PlayerConfigs;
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
}