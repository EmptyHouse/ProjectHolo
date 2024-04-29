using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Services.Lobbies;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;

public class EHNetworkManager : NetworkManager
{ 
    private bool PlayerDataSet;

    public static EHNetworkManager Instance
    {
        get => instance;
        private set => instance = value;
    }
    private static EHNetworkManager instance;

    protected void Awake()
    {
        instance = this;
        EHMatchmakingService.OnPlayerJoinedEvent += OnPlayerJoinedEvent;
    }

    protected virtual void OnDestroy()
    {
        EHMatchmakingService.OnPlayerJoinedEvent -= OnPlayerJoinedEvent;
    }

    public async void LeaveLobbyAndReturnToMenu()
    {
        EHMatchmakingService.LeaveLobby();
    }

    public async void CreateOrJoinLobby()
    {
        await EHMatchmakingService.CreateOrJoinLobby();
        EHBaseScene Notice = EHGameInstance.Instance.GameHUD.FindSceneByName("Notice");
        EHGameInstance.Instance.GameHUD.PopScene(Notice);
        if (EHMatchmakingService.GetLobby() != null)
        {
            EHGameInstance.Instance.GameHUD.PushScene("MatchWait");
        }
    }

    private void OnPlayerJoinedEvent(List<LobbyPlayerJoined> JoinedPlayers)
    {
        foreach (LobbyPlayerJoined Player in JoinedPlayers)
        {
            Debug.LogWarning(Player.Player.Id);
        }

        if (EHMatchmakingService.GetLobby().Players.Count >= 2)
        {
            EHGameInstance.Instance.GameHUD.PopScene("MatchWait");
            EHNetworkMessage Notice = (EHNetworkMessage)EHGameInstance.Instance.GameHUD.FindSceneByName("Notice");
            Notice.ShowMessage("Player Found! Joining!");
        }
    }

    public void SetPlayerDataReceived(byte PlayerId, bool IsSet)
    {
        if (IsSet)
            BeginLoadMatch();
    }

    public void BeginLoadMatch()
    {
        if (!IsHost)
        {
            return;
        }
        
        SceneManager.LoadScene("BaseGameNetworked", LoadSceneMode.Single);
        SceneManager.OnLoadEventCompleted += OnGameSceneLoaded;
    }

    private void OnGameSceneLoaded(string Scenename, LoadSceneMode Loadscenemode, List<ulong> Clientscompleted, List<ulong> Clientstimedout)
    {
        SceneManager.OnLoadEventCompleted -= OnGameSceneLoaded;
        string BGSceneId = EHMatchmakingService.GetLobby().Data[EHNetworkContants.StageKey].Value;
        EHWorldDataRow BGWorldData = EHGameInstance.Instance.DataTableManager.GetWorldDataById(BGSceneId);
        SceneManager.LoadScene(BGWorldData.SceneToLoad, LoadSceneMode.Additive);
    }

    
    
}
