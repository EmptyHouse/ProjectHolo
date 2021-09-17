using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHMainGameOverseer : MonoBehaviour
{
    public enum GameState
    {
        PreGame,
        Intro,
        InMatch,
        EndMatch,
        VictoryScreen,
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

    private List<EHPlayableCharacter> playableCharacter = new List<EHPlayableCharacter>();

    #region game managers
    public EHHitboxManager HitboxManager { get; private set; }
    #endregion game managers

    #region monobehaviour methods
    private void Awake()
    {
        instance = this;
        Application.targetFrameRate = EHTime.DesiredFrameRate;
        InitializeManagers();
    }
    #endregion monobehaviour methods

    private void InitializeManagers()
    {
        HitboxManager.Initialize(this);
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
        public PlayerGameConfig[] PlayerConfigs { get; set; }
    }

    public class PlayerGameConfig
    {
        public string PlayerId { get; set; }
        public string CharacterId { get; set; }
        public int ColorPalette { get; set; }
    }
}
