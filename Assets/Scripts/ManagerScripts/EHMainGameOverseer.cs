using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHMainGameOverseer : MonoBehaviour
{
    public enum GameState
    {
        PreGame, //Game Is Loading
        Intro, //Character Intros Are Playing - Player Input Matters
        GameStart, //Game Start Card
        InMatch, //Players have control of the game - Player Input Matters
        EndRound, // Round has ended
        VictoryScreen, // Victory Screen
    }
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

    private List<EHPlayableCharacter> PlayableCharacters = new List<EHPlayableCharacter>();
    [SerializeField]
    private EHWorldData WorldData;
    #region game managers
    public EHHitboxManager HitboxManager { get; private set; }
    public EHPhysicsManager PhysicsManager { get; private set; }
    #endregion game managers

    #region monobehaviour methods
    private void Awake()
    {
        instance = this;
        Application.targetFrameRate = EHTime.DesiredFrameRate;
        InitializeManagers();
        LoadGameFromGameConfig(DebugGameConfig);
    }

    public void UpdateGameFrame(EHPlayerInput PlayerInput1, EHPlayerInput PlayerInput2)
    {

        HitboxManager.Tick();
        PhysicsManager.Tick();
    }
    #endregion monobehaviour methods

    private void InitializeManagers()
    {
        HitboxManager = new EHHitboxManager();
        HitboxManager.Initialize(this);
        PhysicsManager = new EHPhysicsManager();
        PhysicsManager.Initialize();
    }

    private void SaveGameInstance()
    {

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
