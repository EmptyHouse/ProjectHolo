// #if !PLATFORM_WEBGL
// using Steamworks;
// using UnityEngine;
// using UnityEngine.Events;
// using System.Collections.Generic;
//
// public class EHSteamworksLobby : MonoBehaviour
// {
//     #region unity events
//     public UnityAction OnLobbiesUpdatedEvent;
//     #endregion
//     
//     #region steamworks callbacks
//     protected Callback<LobbyCreated_t> OnLobbyCreatedDel;
//     protected Callback<GameLobbyJoinRequested_t> OnJoinRequestDel;
//     protected Callback<LobbyEnter_t> OnLobbyEnteredDel;
//
//     protected Callback<LobbyMatchList_t> OnLobbyListDel;
//     protected Callback<LobbyDataUpdate_t> OnLobbyDataUpdatedDel;
//
//     public List<CSteamID> AllLobbyIds = new List<CSteamID>();
//     #endregion
//
//     private const int MaxConnections = 2;
//     public ulong CurrentLobbyId;
//     private const string HostAddressKey = "HostAddress";
//     
//     
//     #region monobehaivour methods
//     private void Awake()
//     {
//         // if (EHSteamworksManager.IsInitialized) return;
//
//         OnLobbyCreatedDel = Callback<LobbyCreated_t>.Create(OnLobbyCreated);
//         OnJoinRequestDel = Callback<GameLobbyJoinRequested_t>.Create(OnJoinRequest);
//         OnLobbyEnteredDel = Callback<LobbyEnter_t>.Create(OnLobbyEntered);
//
//         OnLobbyListDel = Callback<LobbyMatchList_t>.Create(OnGetLobbyList);
//         OnLobbyDataUpdatedDel = Callback<LobbyDataUpdate_t>.Create(OnGetLobbyData);
//     }
//     #endregion
//
//     public void HostLobby()
//     {
//         SteamMatchmaking.CreateLobby(ELobbyType.k_ELobbyTypePublic, MaxConnections);
//     }
//
//     private void OnLobbyCreated(LobbyCreated_t pCallback)
//     {
//         
//     }
//
//     private void OnJoinRequest(GameLobbyJoinRequested_t pCallback)
//     {
//         
//     }
//
//     private void OnLobbyEntered(LobbyEnter_t pCallback)
//     {
//         
//     }
//
//     public void JoinLobby(CSteamID LobbyId)
//     {
//         SteamMatchmaking.JoinLobby(LobbyId);
//     }
//     
//    
//
//     
//     public void GetLobbiesList()
//     {
//         if (AllLobbyIds.Count > 0) 
//             AllLobbyIds.Clear();
//         SteamMatchmaking.AddRequestLobbyListResultCountFilter(60);
//         SteamMatchmaking.RequestLobbyList();
//     }
//     
//     private void OnGetLobbyList(LobbyMatchList_t result)
//     {
//         for (int i = 0; i < result.m_nLobbiesMatching; ++i)
//         {
//             CSteamID LobbyId = SteamMatchmaking.GetLobbyByIndex(i);
//             AllLobbyIds.Add(LobbyId);
//             SteamMatchmaking.RequestLobbyData(LobbyId);
//         }
//     }
//     
//     private void OnGetLobbyData(LobbyDataUpdate_t result)
//     {
//         
//     }
//
// }
// #endif