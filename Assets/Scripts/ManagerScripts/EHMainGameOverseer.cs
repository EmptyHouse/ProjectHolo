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
    [SerializeField]
    private FWorldSettings WorldSettings;
    [SerializeField]
    private Transform GameEnvironment;

    #region game managers
    public EHHitboxManager HitboxManager { get; private set; }
    public EHSpawnPoolManager SpawnPool { get; private set; }
    private EHGameSerializationManager GameStateManager;
    private List<ITickable> TickableActorList = new List<ITickable>();
    private EHMatchConfig CachedGameConfig;
    #endregion game managers

    #region monobehaviour methods
    protected override void Start()
    {
        base.Start();
        LoadFromMatchConfig(DebugGameConfig);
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
        WorldSettings.GameHUD.Tick();
    }
    #endregion monobehaviour methods

    private void InitializeManagers()
    {
        GameStateManager = new EHGameSerializationManager();
        GameStateManager.Initialize();
        WorldSettings.GameHUD.InitializeHUD(CachedGameConfig);
    }

    public void LoadFromMatchConfig(EHMatchConfig gameConfig)
    {
        this.CachedGameConfig = gameConfig;
        foreach (FPlayerGameConfig PlayerConfig in gameConfig.PlayerConfigs)
        {
            if (PlayerConfig.CharacterController != null)
            {
                EHBaseController Controller = PlayerConfig.CharacterController;
                TickableActorList.Add(PlayerConfig.CharacterController);
                EHCharacterData CharacterData = EHGameInstance.Instance.DataTableManager.GetCharacterDataById(PlayerConfig.CharacterId);
                if (CharacterData == null)
                {
                    Debug.LogError("Could not find " + PlayerConfig.CharacterId + " in our DataTable");
                }
                EHPlayableCharacter Character = Instantiate(CharacterData.CharacterToLoad, Controller.transform.position, Quaternion.identity);
                Character.PossessCharacter(Controller);
            }
        }
        foreach (FPlayerGameConfig PlayerConfig in gameConfig.PlayerConfigs)
        {
            if (PlayerConfig.CharacterController != null)
            {
                TickableActorList.AddRange(PlayerConfig.CharacterController.CharacterToSpawn.GetAllTickComponents());
            }
        }
    }

    #region getter methodsw
    public Transform GetGameEnvironmentTransform()
    {
        return GameEnvironment;
    }
    #endregion getter methods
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
    public FPlayerGameConfig[] PlayerConfigs;
    // Seed that will be use to generate random values during the match. Should be determined by the host
    public int RandomSeed;
}

// Contains all the information for a player entering a match
[System.Serializable]
public struct FPlayerGameConfig
{
    public EHBaseController CharacterController;
    public string PlayerId;
    public string CharacterId;
    public int ColorPalette;
}

// The 
[System.Serializable]
public struct FWorldSettings
{
    public EHBaseHUD GameHUD;
}