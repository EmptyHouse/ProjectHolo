using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHLobbyNode : EHButton
{
    public LobbyInfo CachedLobbyInfo;

    #region monobehaviour methods
    private void Awake()
    {
        
    }
    #endregion monobehaviour methods

    #region input functions
    public void OnSelectNode()
    {

    }
    #endregion input functions
}

public struct LobbyInfo
{
    public string LobbyHost;
    public string LobbyAddress;
}