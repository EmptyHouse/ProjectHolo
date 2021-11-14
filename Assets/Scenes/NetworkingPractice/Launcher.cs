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
        public int Release = 0;
        public int Version = 1;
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
            base.OnConnectedToMaster();
            Debug.Log("PUN Basics tutorial/Launcher: OnConnectedToMaster was called by PUN");
        }

        public override void OnDisconnected(DisconnectCause cause)
        {
            base.OnDisconnected(cause);
            Debug.LogWarningFormat("PUN Basics Tutorial/Launcher: OnDisconnecte was called by PUN with reason {0}", cause);
        }
        #endregion monobehaviourPunCallbacks Callbacks

        private string GenerateGameVersion()
        {
            return Release.ToString() + "." + Version.ToString();
        }
    }
}

