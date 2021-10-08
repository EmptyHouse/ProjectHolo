using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHMainGameOverseer : MonoBehaviour, ISerializable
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
    private GameConfig DebugGameConfig = new GameConfig();
    #endregion debug

    [SerializeField]
    private EHWorldData WorldData;
    #region game managers
    public EHHitboxManager HitboxManager { get; private set; }
    public EHPhysicsManager PhysicsManager { get; private set; }
    public EHGameState GameState { get; private set; }
    private EHGameSerializationManager GameStateManager;
    private List<ITickable> TickableActorList = new List<ITickable>();
    #endregion game managers

    #region monobehaviour methods
    private void Awake()
    {
        instance = this;
        Application.targetFrameRate = EHTime.DesiredFrameRate;
        InitializeManagers();
        LoadGameFromGameConfig(DebugGameConfig);
    }

    private void Update()
    {
        GameStateManager.SaveGameState();
    }

    public void UpdateGameFrame(EHPlayerInput PlayerInput1, EHPlayerInput PlayerInput2)
    {
        foreach (ITickable Tickable in TickableActorList)
        {
            Tickable.Tick();
        }
    }
    #endregion monobehaviour methods

    private void InitializeManagers()
    {
        GameState = new EHGameState();
        GameState.Initialize();
        HitboxManager = new EHHitboxManager();
        HitboxManager.Initialize(this);
        PhysicsManager = new EHPhysicsManager();
        PhysicsManager.Initialize();
        GameStateManager = new EHGameSerializationManager();
        GameStateManager.Initialize(this);

        TickableActorList.Add(GameState);
    }

    public void ExitGame()
    {
        Destroy(this.gameObject);
    }

    public void LoadGameFromGameConfig(GameConfig gameConfig)
    {

    }

    [System.Serializable]
    public class GameConfig
    {
        public string WorldId;
        public FPlayerGameConfig[] PlayerConfigs;
    }

    [System.Serializable]
    public struct FPlayerGameConfig
    {
        public string PlayerId;
        public string CharacterId;
        public int ColorPalette;
    }
}
