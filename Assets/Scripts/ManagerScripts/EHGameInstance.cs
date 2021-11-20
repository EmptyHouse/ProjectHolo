using System.Collections;
using System.Collections.Generic;
using UnityEngine;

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
