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
    private List<FPlayerGameConfig> PlayerGameConfigs = new List<FPlayerGameConfig>();
    #endregion debug

    private List<EHPlayableCharacter> PlayableCharacters = new List<EHPlayableCharacter>();
    private 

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

    public class GameConfig
    {
        public string WorldId { get; set; }
        public FPlayerGameConfig[] PlayerConfigs { get; set; }
    }

    public struct FPlayerGameConfig
    {
        public string PlayerId { get; set; }
        public string CharacterId { get; set; }
        public int ColorPalette { get; set; }
    }
}
