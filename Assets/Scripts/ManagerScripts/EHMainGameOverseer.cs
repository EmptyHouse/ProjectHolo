using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using EmptyHouseGames.ProjectHolo.Core;

public class EHMainGameOverseer : EHBaseGameMode
{
    #region debug 
    [SerializeField]
    private EHMatchConfig DebugGameConfig = new EHMatchConfig();
    #endregion debug

    #region member variables
    #endregion member variables
    #region game managers
    public EHHitboxManager HitboxManager { get; private set; }
    public EHSpawnPoolManager SpawnPool { get; private set; }
    private EHGameSerializationManager GameStateManager;
    private List<ITickable> TickableActorList = new List<ITickable>();
    private EHMatchConfig CachedGameConfig;
    #endregion game managers

    #region monobehaviour methods
    protected void Awake()
    {
        LoadFromMatchConfig(DebugGameConfig);
    }

    protected override void Start()
    {
        base.Start();
        InitializeManagers();
    }

    protected override void Update()
    {
        UpdateGameFrame();
    }

    public void UpdateGameFrame()
    {
        foreach (ITickable Tickable in TickableActorList)
        {
            Tickable.Tick();
        }
        EHGameInstance.Instance.PhysicsManager.TickManager();
        EHGameInstance.Instance.HitboxManager.TickManager();
        GameState.UpdateGameState();
        EHGameInstance.Instance.GameHUD.Tick();
    }
    #endregion monobehaviour methods

    private void InitializeManagers()
    {
        GameStateManager = new EHGameSerializationManager();
        GameStateManager.Initialize();
    }

    public void LoadFromMatchConfig(EHMatchConfig gameConfig)
    {
        this.CachedGameConfig = gameConfig;
        EHSpawnPoint[] SpawnPoints = FindObjectsOfType<EHSpawnPoint>();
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
                EHBaseController Controller = Instantiate(PlayerConfig.CharacterController, CharacterSpawnPoint.transform.position, Quaternion.identity);
                PlayerControllers.Add(Controller);
                TickableActorList.Add(Controller);
                EHCharacterData CharacterData = EHGameInstance.Instance.DataTableManager.GetCharacterDataById(PlayerConfig.CharacterId);
                if (CharacterData == null)
                {
                    Debug.LogError("Could not find " + PlayerConfig.CharacterId + " in our DataTable");
                }
                EHPlayableCharacter Character = Instantiate(CharacterData.CharacterToLoad, Controller.transform.position, Quaternion.identity);
                Character.PossessCharacter(Controller);
                Character.GetComponent<EHMovementComponent>().IsFacingLeft = CharacterSpawnPoint.IsFacingLeft;
            }
        }
        foreach (EHBaseController PlayerController in PlayerControllers)
        {
            if (PlayerController != null)
            {
                TickableActorList.AddRange(PlayerController.CharacterToSpawn.GetAllTickComponents());
            }
        }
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
    // Player configs will determin the characters being played
    public FPlayerMatchConfig[] PlayerConfigs;
    // Seed that will be use to generate random values during the match. Should be determined by the host
    public int RandomSeed;
}

// Contains all the information for a player entering a match
[System.Serializable]
public struct FPlayerMatchConfig
{
    public EHBaseController CharacterController;
    public int PlayerId;
    public string CharacterId;
    public int ColorPalette;
}

// The 
[System.Serializable]
public struct FWorldSettings
{
    public EHBaseGameMode GameMode;
    public EHBaseHUD GameHUD;
}