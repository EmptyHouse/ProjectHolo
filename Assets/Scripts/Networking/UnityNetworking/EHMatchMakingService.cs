using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;
using UnityEngine.Events;
using Random = UnityEngine.Random;

namespace EmptyHouseGames.ProjectHolo.Network
{
    public struct FLobbyData
    {
        public string Name;
        public int MaxPlayers;
        public string Version;
    }

    public static class EHMatchmakingService
    {
        private const int HeartbeatInterval = 15;
        private const int LobbyRefreshRate = 2;
        private static UnityTransport transport;

        private static Lobby CurrentLobby;
        private static CancellationTokenSource HeartbeatSource;
        private static CancellationTokenSource updateLobbySource;
        private static ILobbyEvents SubscribedLobbyEvents;

        private static UnityTransport Transport
        {
            get => transport != null ? transport : transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
            set => transport = value;
        }


        public static event Action<Lobby> CurrentLobbyRefreshed;

        public static void ResetStatics()
        {
            if (Transport != null)
            {
                Transport.Shutdown();
                Transport = null;
            }

            CurrentLobby = null;
        }

        public const string VersionField = "Version";

        // Retrieve all available lobbies
        public static async Task<List<Lobby>> GatherLobbies()
        {
            QueryLobbiesOptions Options = new QueryLobbiesOptions()
            {
                Count = 15,
                Filters = new List<QueryFilter>()
                {
                    new QueryFilter(QueryFilter.FieldOptions.AvailableSlots, "0", QueryFilter.OpOptions.GT),
                    new QueryFilter(QueryFilter.FieldOptions.IsLocked, "0", QueryFilter.OpOptions.EQ),
                    new QueryFilter(QueryFilter.FieldOptions.S1, Application.version, QueryFilter.OpOptions.EQ),
                }
            };
            QueryResponse AvailableLobbies = await Lobbies.Instance.QueryLobbiesAsync(Options);
            return AvailableLobbies.Results;
        }

        public static async Task<bool> CreateOrJoinLobby()
        {
            List<Lobby> Lobbies = await GatherLobbies();
            if (Lobbies.Count > 0)
            {
                foreach (var Lobby in Lobbies)
                {
                    if (!Lobby.IsLocked && Lobby.Players.Count < Lobby.MaxPlayers)
                    {
                        try
                        {
                            await JoinLobbyWithAllocation(Lobbies[0].Id);
                            return true;
                        }
                        catch (Exception e)
                        {
                            Console.WriteLine(e);
                        }
                    }
                }
            }

            try
            {
                await CreateLobbyWithAllocation(new FLobbyData()
                {
                    MaxPlayers = 2,
                    Name = "QuickPlayLobby",
                    Version = Application.version
                });
                return true;
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
            }
            return false;
        }

        // Create new matchmaking lobby
        public static async Task CreateLobbyWithAllocation(FLobbyData Data)
        {
            Allocation a = await RelayService.Instance.CreateAllocationAsync(Data.MaxPlayers);
            string JoinCode = await RelayService.Instance.GetJoinCodeAsync(a.AllocationId);

            CreateLobbyOptions Options = new CreateLobbyOptions()
            {
                Data = new Dictionary<string, DataObject>()
                {
                    {EHNetworkContants.JoinKey, new DataObject(DataObject.VisibilityOptions.Member, JoinCode)},
                    {EHNetworkContants.StageKey, new DataObject(DataObject.VisibilityOptions.Member, EHNetworkContants.StageTypes[Random.Range(0, EHNetworkContants.StageTypes.Count)])},
                    {EHNetworkContants.VersionKey, new DataObject(DataObject.VisibilityOptions.Public, Data.Version, DataObject.IndexOptions.S1)}
                },
            
            };
            CurrentLobby = await Lobbies.Instance.CreateLobbyAsync(Data.Name, Data.MaxPlayers, Options);
            LobbyEventCallbacks LobbyCallbacks = new LobbyEventCallbacks();
            LobbyCallbacks.LobbyChanged += OnLobbyChangedEvent;
            LobbyCallbacks.LobbyEventConnectionStateChanged += OnLobbyConnectionStateChanged;
            SubscribedLobbyEvents = await Lobbies.Instance.SubscribeToLobbyEventsAsync(CurrentLobby.Id, LobbyCallbacks);
            Transport.SetHostRelayData(a.RelayServer.IpV4, (ushort) a.RelayServer.Port, a.AllocationIdBytes, a.Key,
                a.ConnectionData);
            NetworkManager.Singleton.StartHost();
            Heartbeat();
        }

        private static void OnLobbyConnectionStateChanged(LobbyEventConnectionState LbyConnectionState)
        {
            switch (LbyConnectionState)
            {
                case LobbyEventConnectionState.Unknown:

                    break;
                case LobbyEventConnectionState.Unsubscribed:

                    break;
                case LobbyEventConnectionState.Subscribing:

                    break;
                case LobbyEventConnectionState.Subscribed:

                    break;
                case LobbyEventConnectionState.Unsynced:
                    LeaveLobby();
                    break;
                case LobbyEventConnectionState.Error:
                    LeaveLobby();
                    break;
            }
        }

        public static async Task LockLobby()
        {
            try
            {
                await Lobbies.Instance.UpdateLobbyAsync(CurrentLobby.Id, new UpdateLobbyOptions() {IsLocked = true});
            }
            catch (Exception e)
            {
                Debug.Log($"Failed Closing {e}");
            }
        }

        private static async void PeriodicallyRefreshLobby()
        {
            updateLobbySource = new CancellationTokenSource();
            await Task.Delay(LobbyRefreshRate * 1000);
            while (!updateLobbySource.IsCancellationRequested && CurrentLobby != null)
            {
                CurrentLobby = await Lobbies.Instance.GetLobbyAsync(CurrentLobby.Id);
                CurrentLobbyRefreshed?.Invoke(CurrentLobby);
                await Task.Delay(LobbyRefreshRate * 1000);
            }
        }

        private static async void Heartbeat()
        {
            HeartbeatSource = new CancellationTokenSource();
            while (!HeartbeatSource.IsCancellationRequested && CurrentLobby != null)
            {
                await Lobbies.Instance.SendHeartbeatPingAsync(CurrentLobby.Id);
                await Task.Delay(HeartbeatInterval * 1000);
            }
        }

        public static async Task JoinLobbyWithAllocation(string LobbyId)
        {
            JoinLobbyByIdOptions Options = new JoinLobbyByIdOptions();
            Options.Player = new Player()
            {
                Data = new Dictionary<string, PlayerDataObject>()
                {
                    {VersionField, new PlayerDataObject(PlayerDataObject.VisibilityOptions.Public, Application.version)}
                }
            };
            CurrentLobby = await Lobbies.Instance.JoinLobbyByIdAsync(LobbyId);
            JoinAllocation A =
                await RelayService.Instance.JoinAllocationAsync(CurrentLobby.Data[EHNetworkContants.JoinKey].Value);
            Transport.SetClientRelayData(A.RelayServer.IpV4, (ushort) A.RelayServer.Port, A.AllocationIdBytes, A.Key,
                A.ConnectionData, A.HostConnectionData);
            NetworkManager.Singleton.StartClient();
        }

        public static async void LeaveLobby()
        {
            HeartbeatSource?.Cancel();
            updateLobbySource?.Cancel();
            if (SubscribedLobbyEvents != null)
            {
                await SubscribedLobbyEvents.UnsubscribeAsync();
            }

            if (CurrentLobby != null)
            {
                try
                {
                    if (CurrentLobby.HostId == EHAuthenticationService.PlayerId)
                    {
                        await Lobbies.Instance.DeleteLobbyAsync(CurrentLobby.Id);
                        EHNetworkManager.Instance.Shutdown();
                    }
                    else
                    {
                        await Lobbies.Instance.RemovePlayerAsync(CurrentLobby.Id, EHAuthenticationService.PlayerId);
                        EHNetworkManager.Instance.Shutdown();
                    }
                    CurrentLobby = null;
                }
                catch (Exception e)
                {
                    Debug.Log(e);
                }
            }
        }

        public static Lobby GetLobby() => CurrentLobby;
    
        #region lobby events

        public static UnityAction<List<LobbyPlayerJoined>> OnPlayerJoinedEvent;
        public static UnityAction<List<int>> OnPlayerLeftEvent;
    
        private static void OnLobbyChangedEvent(ILobbyChanges LobbyChanges)
        {
            if (LobbyChanges.PlayerJoined.Changed)
            {
                OnPlayerJoinedEvent?.Invoke(LobbyChanges.PlayerJoined.Value);
            }

            if (LobbyChanges.PlayerLeft.Changed)
            {
                OnPlayerLeftEvent?.Invoke(LobbyChanges.PlayerLeft.Value);
            }
        }
        #endregion 
    }
}