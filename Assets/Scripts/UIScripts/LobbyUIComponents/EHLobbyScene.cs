using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHLobbyScene : EHBaseScene
{
    private const string PopupSceneName = "Popup";

    private List<EHLobbyNode> ActiveLobbyList = new List<EHLobbyNode>();
    private EHLobby Lobby;

    #region monobehaviour methods
    protected override void Awake()
    {
        base.Awake();
        Lobby = GetComponent<EHLobby>();
        Lobby.OnJoinLobbyEvent.AddListener(OnJoinLobbyEvent);
        Lobby.OnConnectedEvent.AddListener(OnConnectedEvent);
        Lobby.OnDisconnectedEvent.AddListener(OnDisconnectedEvent);
    }
    #endregion monobehaviour methods

    #region input event methods
    public void OnCreateLobby()
    {
    }

    public void OnJoinLobby()
    {

    }

    public void OnQuickMatch()
    {
        AssociatedHUD.PushScene(PopupSceneName);
        Lobby.JoinRandomRoom();
    }
    #endregion input event methods

    private void OnJoinLobbyEvent(bool Success, string Error)
    {

    }

    private void OnCreateLobbyEvent()
    {

    }

    private void OnDisconnectedEvent(string Error)
    {
        
    }

    private void OnConnectedEvent()
    {

    }
}
