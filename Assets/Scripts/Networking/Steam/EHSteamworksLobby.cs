using System;
using System.Collections;
using System.Collections.Generic;
using Steamworks;
using UnityEngine;

public class EHSteamworksLobby : MonoBehaviour
{
    
    #region steamworks callbacks
    protected Callback<LobbyCreated_t> OnLobbyCreatedDel;
    protected Callback<GameLobbyJoinRequested_t> OnJoinRequestDel;
    protected Callback<LobbyEnter_t> OnLobbyEnteredDel;

    protected Callback<LobbyMatchList_t> OnLobbyListDel;
    protected Callback<LobbyDataUpdate_t> OnLobbyDataUpdatedDel;

    //public List<CSteamID> LobbyList;
    #endregion

    public ulong CurrentLobbyId;
    private const string HostAddressKey = "HostAddress";
    
    
    #region monobehaivour methods
    private void Awake()
    {
        if (EHSteamworksManager.IsInitialized) return;

        OnLobbyCreatedDel = Callback<LobbyCreated_t>.Create(OnLobbyCreated);
        OnJoinRequestDel = Callback<GameLobbyJoinRequested_t>.Create(OnJoinRequest);
        OnLobbyEnteredDel = Callback<LobbyEnter_t>.Create(OnLobbyEntered);

        OnLobbyListDel = Callback<LobbyMatchList_t>.Create(OnGetLobbyList);
        OnLobbyDataUpdatedDel = Callback<LobbyDataUpdate_t>.Create(OnGetLobbyData);
    }
    #endregion

    public void HostLobby()
    {
        
    }

    private void OnLobbyCreated(LobbyCreated_t pCallback)
    {
        
    }

    private void OnJoinRequest(GameLobbyJoinRequested_t pCallback)
    {
        
    }

    private void OnLobbyEntered(LobbyEnter_t pCallback)
    {
        
    }

    public void JoinLobby(CSteamID LobbyId)
    {
        
    }
    
    private void OnGetLobbyList(LobbyMatchList_t result)
    {
    
    }

    private void OnGetLobbyData(LobbyDataUpdate_t result)
    {
        
    }
}
