using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Events;

using Newtonsoft.Json;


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
            if (instance == null)
            {
                instance = GameObject.FindObjectOfType<EHGameInstance>();
            }
            return instance;
        }
    }

    #region game instance events
    public UnityAction OnGameClosedEvent;
    #endregion game instance events

    #region game config members
    public EHGameConfig GameConfig { get; private set; }
    // Keeps track of the current state of the game
    public EHGameState GameState { get; private set; }
    // Performs various functions for the game. Can be swapped out between levels
    public EHBaseGameOverseer GameMode { get; private set; }
    // The hud of our game.
    public EHGameHUD GameHUD { get; private set; }
    #endregion game config members

    #region game managers
    public EHDataTableManager DataTableManager { get; private set; }
    #endregion game managers

    #region scene loading members
    public float SceneLoadProgress { get; private set; }
    #endregion scene loading members

    #region monobehaviour methods
    private void Awake()
    {
        if (instance != null)
        {
            Debug.LogWarning("There is already an instance of our game instance in the world. Destroying this instance");
            Destroy(this.gameObject);
            return;
        }
        instance = this;
        Application.targetFrameRate = EHTime.DesiredFrameRate;
        DontDestroyOnLoad(this.gameObject);
    }

    private void OnApplicationQuit()
    {
        
    }
    #endregion monobehaviour methods

    #region getter functions
    //
    public EHGameState GetGameState()
    {
        return GameState;
    }

    public EHBaseGameOverseer GetGameMode()
    {
        return GameMode;
    }
    #endregion getter functions

    public void SetGameConfig(EHGameConfig gameConfig)
    {
        this.GameConfig = gameConfig;

    }

    // Load a new world
    public void LoadLevel(SceneField Scene, bool IsActiveScene = true)
    {
        StartCoroutine(AsyncLoadScene(Scene, IsActiveScene));
    }

    public void OnLoadLevelComplete(SceneField Scene)
    {
        Debug.Log(Scene.SceneName + " Completed Load");
    }

    private IEnumerator AsyncLoadScene(SceneField Scene, bool IsActiveScene)
    {
        AsyncOperation LoadLevelTask = SceneManager.LoadSceneAsync(Scene.SceneName, LoadSceneMode.Single);
        while (!LoadLevelTask.isDone)
        {
            yield return null;
        }
        OnLoadLevelComplete(Scene);
    }
}