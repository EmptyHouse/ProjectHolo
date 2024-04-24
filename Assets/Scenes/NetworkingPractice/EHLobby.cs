// using System.Collections;
// using System.Collections.Generic;
// using System;
// using Photon.Bolt.Matchmaking;
// using Photon.Bolt.Utils;
// using Photon.Bolt;
// using UdpKit;
// using UdpKit.Platform.Photon;
// using UnityEngine;
// using UnityEngine.Events;
// using UdpKit.Platform;
// using UnityEngine.InputSystem;
// using EmptyHouseGames.ProjectHolo.Network;
// public class EHLobby : GlobalEventListener
// {
//     public SceneField SceneToLoad;
//     #region events
//     //public UnityEvent<bool, string> OnJoinLobbyEvent;
//     //public UnityEvent OnConnectedEvent;
//     //public UnityEvent<string> OnDisconnectedEvent;
//
//     //public UnityEvent OnCreatedRoomEvent;
//     //public UnityEvent OnPlayerJoinedRoomEvent;
//     //public UnityEvent OnPlayerLeftRoomEvent;
//     #endregion events
//
//     #region private serializable fields
//
//     #endregion private serializable fields
//
//     #region private fields
//     [SerializeField]
//     private List<FServerRegion> AvailableRegions = new List<FServerRegion>();
//
//     //[SerializeField]
//     //[Tooltip("The maximum number or players that can be in a room")]
//     //private byte MaxPlayerPerRoom = 2;
//
//     private int Release = 0;
//     private int Version = 1;
//     #endregion private fields
//
//     #region monobehaviour methods
//     private void Awake()
//     {
//         
//     }
//
//     private void Start()
//     {
//     }
//
//     private void Update()
//     {
//         if (Keyboard.current.iKey.wasPressedThisFrame)
//         {
//             SetupSession(SceneToLoad.SceneName, 0);
//         }
//     }
//     #endregion monobehaviour methods
//
//     #region public methods
//     /// <summary>
//     /// Start the connection process
//     /// -If already connected, we attempt joining a random room
//     /// - If not yet connected Connct this applicateion instance to Photon Cloud Network
//     /// </summary>
//     public void Connect()
//     {
//         if (BoltNetwork.IsRunning)
//         {
//             PhotonSession Session = (PhotonSession)BoltMatchmaking.CurrentSession;
//             BoltLog.Warn(Session.HostName);
//             if (Session != null)
//             {
//                 BoltLog.Warn("IsOpen: {0}, IsVisible: {1}", Session.IsOpen, Session.IsVisible);
//                 foreach (var Key in Session.Properties.Keys)
//                 {
//                     BoltLog.Warn("{0} = {1}", Key, Session.Properties.Keys);
//                 }
//             }
//         }
//         else
//         {
//             CreateServer();
//         }
//     }
//
//
//     public override void SessionListUpdated(Map<Guid, UdpSession> sessionList)
//     {
//         Debug.LogFormat("Session list updated: {0} total sessions", sessionList.Count);
//         foreach (var session in sessionList)
//         {
//             Debug.Log(session.Value.HostName);
//             UdpSession udpSession = session.Value as UdpSession;
//
//             if (udpSession.Source == UdpSessionSource.Photon)
//             {
//                 BoltMatchmaking.JoinSession(udpSession);
//             }
//         }
//     }
//
//     private void SetupSession(string Map, int GameType)
//     {
//         if (BoltNetwork.IsServer)
//         {
//             string matchName = Guid.NewGuid().ToString();
//             var customToken = new PhotonRoomProperties();
//             customToken.AddRoomProperty("m", Map);
//             customToken.AddRoomProperty("t", GameType);
//
//             BoltMatchmaking.CreateSession(
//                     sessionID: matchName,
//                     sceneToLoad: Map,
//                     token: customToken
//                 );
//         }
//         else
//         {
//             BoltLog.Warn("Only the server can create sessions");
//         }
//     }
//
//     private void UpdateSession(string Map, int GameType)
//     {
//         if (BoltNetwork.IsRunning && BoltNetwork.IsServer)
//         {
//             var updateToken = new PhotonRoomProperties();
//             updateToken.AddRoomProperty("m", Map);
//             updateToken.AddRoomProperty("t", GameType);
//             BoltMatchmaking.UpdateSession(updateToken);
//         }
//         else
//         {
//             BoltLog.Warn("Only the server can update sessions");
//         }
//     }
//
//     public void JoinRandomRoom()
//     {
//         if (BoltNetwork.IsRunning && BoltNetwork.IsClient)
//         {
//             BoltMatchmaking.JoinRandomSession();
//         }
//         else
//         {
//         }
//     }
//
//     public void CreateServer()
//     {
//         BoltLauncher.StartServer();
//     }
//
//     public void CreateClient()
//     {
//         BoltLauncher.StartClient();
//     }
//     #endregion public methods
//
//     #region monobehaviourPunCallbacks Callbacks
//     public override void BoltStartBegin()
//     {
//         EHNetworkManager.InitializeInputChannel();
//     }
//
//     public override void BoltStartDone()
//     {
//         if (BoltNetwork.IsServer)
//         {
//             string matchName = System.Guid.NewGuid().ToString();
//             BoltMatchmaking.CreateSession(
//                     sessionID: matchName,
//                     sceneToLoad: SceneToLoad.SceneName
//                 );
//         }
//     }
//
//     public override void Connected(BoltConnection connection)
//     {
//         Debug.Log("Photon Connected: " + connection.ConnectionId);
//     }
//     public override void SessionConnected(UdpSession session, IProtocolToken token)
//     {
//         base.SessionConnected(session, token);
//         Debug.Log("Session Connected");
//     }
//
//     public override void SessionConnectFailed(UdpSession session, IProtocolToken token, UdpSessionError errorReason)
//     {
//         base.SessionConnectFailed(session, token, errorReason);
//         Debug.Log("Connection Failed");
//     }
//
//     public override void SessionCreatedOrUpdated(UdpSession session)
//     {
//         base.SessionCreatedOrUpdated(session);
//         Debug.Log("Connection Created Or Updated");
//     }
//
//     public override void SessionCreationFailed(UdpSession session, UdpSessionError errorReason)
//     {
//         base.SessionCreationFailed(session, errorReason);
//         Debug.Log("Sesseion Creation Failed");
//     }
//     #endregion monobehaviourPunCallbacks Callbacks
//
//     private string GenerateGameVersion()
//     {
//         return Release.ToString() + "." + Version.ToString();
//     }
//
//     private void UpdateRegion()
//     {
//         if (!BoltNetwork.IsRunning)
//         {
//             // Udate this later so that we can have mutliple regions
//             var targetRegion = PhotonRegion.GetRegion(PhotonRegion.Regions.US);
//             BoltRuntimeSettings.instance.UpdateBestRegion(targetRegion);
//             Debug.LogFormat("Update region to {0}", targetRegion.Name);
//         }
//         BoltLauncher.SetUdpPlatform(new PhotonPlatform());
//     }   
// }
//
// public struct FServerRegion
// {
//     public string DisplayName;
//     public PhotonRegion.Regions Region;
// }
//
// public class UserToken : IProtocolToken
// {
//     public string userName;
//     public string password;
//
//     public void Read(UdpPacket packet)
//     {
//         
//     }
//
//     public void Write(UdpPacket packet)
//     {
//     }
// }
