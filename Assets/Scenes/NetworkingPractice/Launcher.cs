using System.Collections;
using System.Collections.Generic;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

namespace com.emptyhouse.projectholo
{
    public class Launcher : MonoBehaviourPunCallbacks
    {
        #region private serializable fields

        #endregion private serializable fields

        #region private fields

        [SerializeField]
        [Tooltip("The maximum number or players that can be in a room")]
        private byte MaxPlayers = 2;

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
        public void Connect()
        {
            if (PhotonNetwork.IsConnected)
            {
                PhotonNetwork.JoinRandomRoom();
            }
            else
            {
                PhotonNetwork.ConnectUsingSettings();
                PhotonNetwork.GameVersion = GenerateGameVersion();
            }
        }
        #endregion public methods

        #region monobehaviourPunCallbacks Callbacks
        public override void OnConnectedToMaster()
        {
            Debug.Log("PUN Basics tutorial/Launcher: OnConnectedToMaster was called by PUN");
        }

        public override void OnDisconnected(DisconnectCause cause)
        {
            Debug.LogWarningFormat("PUN Basics Tutorial/Launcher: OnDisconnecte was called by PUN with reason {0}", cause);
        }

        public override void OnJoinRandomFailed(short returnCode, string message)
        {
            Debug.Log("PUN Basics Tutorial/Laucnher:OnJoinRandomFailed() was called by PUN. No random rooom available. Creating a new one! \nCalling: PhotonNetwork.CreateRoom");
            PhotonNetwork.CreateRoom(null, new RoomOptions()
            {
                MaxPlayers = this.MaxPlayers
            });
        }

        public override void OnJoinedRoom()
        {
            Debug.Log("PUN Basics Tutorial/Laauncher: OnJoinedRoom() called by PUN. Now this client is in a room.");
        }
        #endregion monobehaviourPunCallbacks Callbacks

        private string GenerateGameVersion()
        {
            return Release.ToString() + "." + Version.ToString();
        }
    }
}

