using System;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo.DataTables;
using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.UI.HUD;
using EmptyHouseGames.ProjectHolo.UI.Networked;
using Unity.Netcode;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EmptyHouseGames.ProjectHolo.Network
{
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
            if (instance)
            {
                Destroy(this.gameObject);
                return;
            }
            instance = this;
            EHMatchmakingService.OnPlayerJoinedEvent += OnPlayerJoinedEvent;
        }

        protected virtual void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
                EHMatchmakingService.OnPlayerJoinedEvent -= OnPlayerJoinedEvent;
            }
        }

        public async void LeaveLobbyAndReturnToMenu()
        {
            EHMatchmakingService.LeaveLobby();
        }

        public async void CreateOrJoinLobby()
        {
            bool Succeeded = await EHMatchmakingService.CreateOrJoinLobby();
            if (Succeeded)
            {
                EHBaseScene Notice = EHGameInstance.Instance.GameHUD.FindSceneByName("Notice");
                EHGameInstance.Instance.GameHUD.PopScene(Notice);
                if (EHMatchmakingService.GetLobby() != null)
                {
                    EHGameInstance.Instance.GameHUD.PushScene("MatchWait");
                }
            }
        
        }

        private async void OnPlayerJoinedEvent(List<LobbyPlayerJoined> JoinedPlayers)
        {
            foreach (LobbyPlayerJoined Player in JoinedPlayers)
            {
                Debug.LogWarning(Player.Player.Id);
            }

            if (EHMatchmakingService.GetLobby().Players.Count >= 2)
            {
                EHGameInstance.Instance.GameHUD.PopScene("MatchWait");
                await EHMatchmakingService.LockLobby();
                EHNetworkMessage Notice = (EHNetworkMessage)EHGameInstance.Instance.GameHUD.FindSceneByName("Notice");
                Notice.ShowMessage("Mul_PlrJn");
            }
        }

        public void SetPlayerDataReceived(byte PlayerId, bool IsSet)
        {
            if (IsSet)
                BeginLoadMatch();
        }

        private async void BeginLoadMatch()
        {
            if (!IsHost)
            {
                return;
            }
        
            SceneManager.LoadScene("BaseGameNetworked", LoadSceneMode.Single);
            SceneManager.OnLoadEventCompleted += OnGameSceneLoaded;
        }

        public static bool VerifyPlayersValidInLobby(Player player)
        {
            if (player.Data == null ||
                !player.Data.ContainsKey(EHMatchmakingService.VersionField) ||
                player.Data[EHMatchmakingService.VersionField].Value != Application.version)
            {
                return false;
            }
            return true;
        }

        private void OnGameSceneLoaded(string SceneName, LoadSceneMode loadSceneMode, List<ulong> Clientscompleted, List<ulong> Clientstimedout)
        {
            if (Clientstimedout.Count > 0)
            {
                Debug.LogError("There Was a problem loading our game");
            }

            if (Clientscompleted.Count >= 2 && loadSceneMode == LoadSceneMode.Single)
            {
                string BGSceneId = EHMatchmakingService.GetLobby().Data[EHNetworkContants.StageKey].Value;
                EHWorldDataRow BGWorldData = EHGameInstance.Instance.DataTableManager.GetWorldDataById(BGSceneId);
                SceneManager.LoadScene(BGWorldData.SceneToLoad, LoadSceneMode.Additive);
                SceneManager.OnSynchronizeComplete += SceneManagerOnOnSynchronizeComplete;
            }
            if (Clientscompleted.Count >= 2 && loadSceneMode == LoadSceneMode.Additive)
            {
                SceneManager.OnLoadEventCompleted -= OnGameSceneLoaded;
                EHNetworkedGameMode_DelayBased NetGameMode =
                    (EHNetworkedGameMode_DelayBased) EHGameInstance.Instance.GameMode;
                NetGameMode.BeginPlayerSync();
            }
        }

        private void SceneManagerOnOnSynchronizeComplete(ulong Clientid)
        {
            throw new NotImplementedException();
        }

        public void BeginExitMatchAndReturnToLobby()
        {
            if (!IsHost)
            {
                return;
            }
            SceneManager.LoadScene("MainMenuOnline", LoadSceneMode.Single);
            SceneManager.OnLoadEventCompleted += OnMainMenuSceneLoaded;

        }

        private void OnMainMenuSceneLoaded(string Scenename, LoadSceneMode Loadscenemode, List<ulong> Clientscompleted, List<ulong> Clientstimedout)
        {
            SceneManager.OnLoadEventCompleted -= OnMainMenuSceneLoaded;
            EHMatchmakingService.LeaveLobby();
        }
    }
}