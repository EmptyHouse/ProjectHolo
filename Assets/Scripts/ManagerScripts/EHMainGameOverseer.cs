using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHMainGameOverseer : MonoBehaviour
{
    private static EHMainGameOverseer instance;
    public static EHMainGameOverseer Instance
    {
        get
        {
            if (instance == null)
            {
                instance = GameObject.FindObjectOfType<EHMainGameOverseer>();
            }
            return instance;
        }
    }
    #region debug 
    [SerializeField]
    private EHGameConfig DebugGameConfig = new EHGameConfig();
    #endregion debug

    #region member variables
    #endregion member variables
    [SerializeField]
    private FWorldSettings WorldSettings;
    [SerializeField]
    private Transform GameEnvironment;
    #region game managers
    public EHHitboxManager HitboxManager { get; private set; }
    public EHPhysicsManager PhysicsManager { get; private set; }
    public EHSpawnPoolManager SpawnPool { get; private set; }
    public EHGameState GameState { get; private set; }
    private EHGameSerializationManager GameStateManager;
    private List<ITickable> TickableActorList = new List<ITickable>();
    private EHGameConfig CachedGameConfig;
    #endregion game managers

    #region monobehaviour methods
    private void Awake()
    {
        instance = this;
        GameState = new EHGameState();
        LoadGameFromGameConfig(DebugGameConfig);
        InitializeManagers();
    }

    private void Update()
    {
        UpdateGameFrame();
    }

    public void UpdateGameFrame()
    {
        foreach (ITickable Tickable in TickableActorList)
        {
            Tickable.Tick();
        }
        PhysicsManager.TickManager();
        HitboxManager.TickManager();
        GameState.UpdateGameState();
        WorldSettings.GameHUD.Tick();
    }
    #endregion monobehaviour methods

    private void InitializeManagers()
    {
        HitboxManager = new EHHitboxManager();
        HitboxManager.Initialize(CachedGameConfig);
        PhysicsManager = new EHPhysicsManager();
        PhysicsManager.Initialize(CachedGameConfig);
        GameStateManager = new EHGameSerializationManager();
        GameStateManager.Initialize(CachedGameConfig);
        WorldSettings.GameHUD.InitializeHUD(CachedGameConfig);
    }

    public void ExitGame()
    {
        Destroy(this.gameObject);
    }

    public void LoadGameFromGameConfig(EHGameConfig gameConfig)
    {
        this.CachedGameConfig = gameConfig;
        foreach (FPlayerGameConfig PlayerConfig in gameConfig.PlayerConfigs)
        {
            if (PlayerConfig.CharacterController != null)
            {
                TickableActorList.Add(PlayerConfig.CharacterController);
                //PLACEHOLDER. REMOVE THIS WITH A BETTER WAY TO GET THE PLAYER NUMBER.

                //((EHPlayerController)PlayerConfig.CharacterController).SetPlayerNumber((byte)TickableActorList.Count);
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
public class EHGameConfig
{
    public string WorldId;
    public FPlayerGameConfig[] PlayerConfigs;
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