using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;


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

    #region game config members
    public EHGameConfig GameConfig { get; private set; }
    public EHGameState GameState { get; private set; }
    public EHBaseGameOverseer Overseer { get; private set; }
    public EHGameHUD GameHUD { get; private set; }
    #endregion game config members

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
    #endregion monobehaviour methods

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
