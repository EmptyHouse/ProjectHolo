// using System.Collections;
// using System.Collections.Generic;
// using UnityEngine;
//
// public class EHLobbyScene : EHBaseScene
// {
//     private const string PopupSceneName = "Popup";
//
//     private List<EHLobbyNode> ActiveLobbyList = new List<EHLobbyNode>();
//     private EHLobby Lobby;
//
//     #region monobehaviour methods
//     protected override void Awake()
//     {
//         base.Awake();
//         Lobby = GetComponent<EHLobby>();
//         
//     }
//     #endregion monobehaviour methods
//
//     #region input event methods
//     public void OnCreateLobby()
//     {
//         Lobby.CreateServer();
//     }
//
//     public void OnJoinLobby()
//     {
//         Lobby.CreateClient();
//     }
//
//     public void OnQuickMatch()
//     {
//         
//     }
//     #endregion input event methods
//
//     private void OnJoinLobbyEvent(bool Success, string Error)
//     {
//
//     }
//
//     private void OnCreateLobbyEvent()
//     {
//
//     }
//
//     private void OnDisconnectedEvent(string Error)
//     {
//         
//     }
//
//     private void OnConnectedEvent()
//     {
//
//     }
// }
