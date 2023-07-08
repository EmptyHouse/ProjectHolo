using System;
using System.Collections;
using UnityEngine;
using Steamworks;
using UnityEngine.InputSystem;

public class EHSteamworksManager : MonoBehaviour
{
    public const int SteamAppId = 1000;
    public static EHSteamworksManager Instance => instance;
    public static bool IsInitialized => instance != null && instance.isInitialized;
    private static EHSteamworksManager instance;
    protected Callback<GameOverlayActivated_t> GameOverlayActivatedDel;
    protected CallResult<NumberOfCurrentPlayers_t> NumberOfCurrentPlayerRes;
    private bool isInitialized;

    #region monobehaivour methods
    private void Awake()
    {
        if (Application.platform != RuntimePlatform.WindowsPlayer || !Application.isEditor)
        {
            Destroy(this);
            Debug.LogWarning("Steamworks is not supported on this platform: " + Application.platform);
            return;
        }
        
        instance = this;
        try
        {
            // TO-DO Remove this commented code when actually using steamworks...
            // if (SteamAPI.RestartAppIfNecessary((AppId_t) SteamAppId))
            // {
            //     Application.Quit();
            //     return;
            // }
        }
        catch (System.DllNotFoundException e)
        {
            Debug.LogError("Steamworks.NET] Could not load [lib]steam_api.dll/so/sylib. It's likely not in the current location. Refer ot the README for more details: \n" + e, this);
            Application.Quit();
            return;
        }
        GameOverlayActivatedDel = Callback<GameOverlayActivated_t>.Create(OnGameOverlayActivated);
        isInitialized = SteamAPI.Init();
        if (!IsInitialized)
        {
            Debug.LogError("[Steamworks.NET] SteamAPI_Init() failed. Refer to Valve's documentation or the comment above this line for more information: ", this);
            return;
        }
    }

    private void Update()
    {
        // DebugFunctions();
    }

    #endregion monobehaivour methods
    
    #region callback functions
    private void OnGameOverlayActivated(GameOverlayActivated_t pCallback)
    {
        
    }
    #endregion
    
    #region callresult functions

    private void OnNumberOfCurrentPlayers(NumberOfCurrentPlayers_t pCallback, bool IOFailure)
    {
        if (pCallback.m_bSuccess != 1 || IOFailure)
        {
            Debug.LogError("There was an error retrieving the NumberOfCurrentPlayers.");
        }
        else
        {
            Debug.Log("The number of players playing our game: " + pCallback.m_cPlayers);
        }
    }
    #endregion

    private void DebugFunctions()
    {
        if (Keyboard.current.digit1Key.wasPressedThisFrame)
        {
            SteamAPICall_t Handle = SteamUserStats.GetNumberOfCurrentPlayers();
            NumberOfCurrentPlayerRes.Set(Handle);
            Debug.Log("Called GetNumberOfCurrentPlayers()");
        }
    }
}
