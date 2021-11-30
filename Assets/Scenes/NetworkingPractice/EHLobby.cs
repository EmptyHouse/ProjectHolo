using System.Collections;
using System.Collections.Generic;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using UnityEngine.Events;

public class EHLobby : MonoBehaviourPunCallbacks
{
    public SceneField SceneToLoad;
    #region events
    public UnityEvent<bool, string> OnJoinLobbyEvent;
    public UnityEvent OnConnectedEvent;
    public UnityEvent<string> OnDisconnectedEvent;

    public UnityEvent OnCreatedRoomEvent;
    public UnityEvent OnPlayerJoinedRoomEvent;
    public UnityEvent OnPlayerLeftRoomEvent;
    #endregion events

    #region private serializable fields

    #endregion private serializable fields

    #region private fields
    [SerializeField]
    [Tooltip("The maximum number or players that can be in a room")]
    private byte MaxPlayerPerRoom = 2;

    private int Release = 0;
    private int Version = 1;
    #endregion private fields

    #region monobehaviour methods
    private void Awake()
    {
        PhotonNetwork.AutomaticallySyncScene = true;
    }

    private void Start()
    {
        Connect();
    }
    #endregion monobehaviour methods

    #region public methods
    /// <summary>
    /// Start the connection process
    /// -If already connected, we attempt joining a random room
    /// - If not yet connected Connct this applicateion instance to Photon Cloud Network
    /// </summary>
    public void Connect()
    {
        if (!PhotonNetwork.IsConnected)
        {
            PhotonNetwork.ConnectUsingSettings();
            PhotonNetwork.GameVersion = GenerateGameVersion();
        }
    }

    public void JoinRandomRoom()
    {
        PhotonNetwork.JoinRandomRoom();
    }
    #endregion public methods

    #region monobehaviourPunCallbacks Callbacks
    public override void OnConnectedToMaster()
    {
        Debug.Log("PUN Basics tutorial/Launcher: OnConnectedToMaster was called by PUN");
        OnConnectedEvent?.Invoke();
    }

    public override void OnDisconnected(DisconnectCause cause)
    {
        Debug.LogWarningFormat("PUN Basics Tutorial/Launcher: OnDisconnecte was called by PUN with reason {0}", cause);
        OnDisconnectedEvent?.Invoke(cause.ToString());
    }

    public override void OnJoinRandomFailed(short returnCode, string message)
    {
        Debug.Log("PUN Basics Tutorial/Laucnher:OnJoinRandomFailed() was called by PUN. No random rooom available. Creating a new one! \nCalling: PhotonNetwork.CreateRoom");
        PhotonNetwork.CreateRoom(null, new RoomOptions()
        {
            MaxPlayers = this.MaxPlayerPerRoom
        });
    }

    public override void OnJoinedRoom()
    {
        Debug.Log("PUN Basics Tutorial/Laauncher: OnJoinedRoom() called by PUN. Now this client is in a room.");
        if (PhotonNetwork.LocalPlayer.IsMasterClient)
        {
            OnCreatedRoomEvent?.Invoke();
        }
        else
        {
            OnJoinLobbyEvent?.Invoke(true, "");
        }
    }

    public override void OnLeftLobby()
    {
        base.OnLeftLobby();
    }

    public void LeaveLobby()
    {
        PhotonNetwork.LeaveLobby();
    }

    public override void OnLeftRoom()
    {
        base.OnLeftRoom();
    }

    public void LeaveRoom()
    {
        PhotonNetwork.LeaveRoom();
    }

    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        Debug.Log("Player Left Room: " + newPlayer.NickName);
        if (PhotonNetwork.IsMasterClient && PhotonNetwork.PlayerList.Length >= MaxPlayerPerRoom)
        {
            PhotonNetwork.LoadLevel(SceneToLoad);
        }
    }

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        Debug.Log("Player Left Room: " + otherPlayer.NickName);
    }
    #endregion monobehaviourPunCallbacks Callbacks

    private string GenerateGameVersion()
    {
        return Release.ToString() + "." + Version.ToString();
    }
}
