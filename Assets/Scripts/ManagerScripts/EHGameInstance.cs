using System.Collections;
using System.Collections.Generic;
using UnityEngine;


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
    #endregion game config members

    #region monobehaviour methods
    private void Awake()
    {
        if (instance == null)
        {
            Debug.LogWarning("There is already an instance of our game instance in the world. Destroying this instance");
            Destroy(this.gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(this.gameObject);
    }
    #endregion monobehaviour methods

    public void SetGameConfig(EHGameConfig gameConfig)
    {
        this.GameConfig = gameConfig;
    }
}
