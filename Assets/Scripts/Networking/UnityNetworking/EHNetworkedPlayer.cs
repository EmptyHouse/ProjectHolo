using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.Controllers;
using EmptyHouseGames.ProjectHolo.DataTables;
using EmptyHouseGames.ProjectHolo.Managers;

using Unity.Netcode;
using UnityEngine;


namespace EmptyHouseGames.ProjectHolo.Network
{
    /// <summary>
    /// FInputPacket in a form Netcode can send
    /// </summary>
    public struct FNetworkInputPacket : INetworkSerializable
    {
        public FInputPacket Packet;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Packet.FirstInput);
            serializer.SerializeValue(ref Packet.NextExpectedInput);
            serializer.SerializeValue(ref Packet.Advantage);
            serializer.SerializeValue(ref Packet.Inputs);
        }
    }

    /// <summary>
    /// Fingerprint of a confirmed frame. Both players must have the same one, or the match has desynced
    /// </summary>
    public struct FStateFingerprint : INetworkSerializable
    {
        public int Round;
        public int Frame;
        public ulong Total;
        public ushort[] ObjectHashes;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Round);
            serializer.SerializeValue(ref Frame);
            serializer.SerializeValue(ref Total);
            serializer.SerializeValue(ref ObjectHashes);
        }
    }

    public struct FNetworkCharacterData : INetworkSerializable
    {
        public byte PlayerId;
        public byte CharacterId;
        public byte CharacterColor;

        public bool IsValid() => PlayerId != 0;
    
        public void NetworkSerialize<T>(BufferSerializer<T> Serializer) where T : IReaderWriter
        {
            Serializer.SerializeValue(ref PlayerId);
            Serializer.SerializeValue(ref CharacterId);
            Serializer.SerializeValue(ref CharacterColor);
        }
    }

    public class EHNetworkedPlayer : NetworkBehaviour
    {
        private bool IsPlayerDataSet;
        public NetworkVariable<FNetworkCharacterData> PlayerData = new NetworkVariable<FNetworkCharacterData>(writePerm: NetworkVariableWritePermission.Owner);

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();   
            PlayerData.Initialize(this);
            PlayerData.OnValueChanged += OnCharacterDataUpdate;
            if (IsLocalPlayer)
            {
                int PlayerId = IsHost ? 1 : 2;
                EHGameUserSettings GameSettings = EHGameInstance.Instance.GetGameUserSettings();
                if (GameSettings)
                {
                    PlayerData.Value = new FNetworkCharacterData()
                    {
                        PlayerId = (byte) PlayerId,
                        CharacterId = (byte) GameSettings.GetOnlineCharacterId(),
                        CharacterColor = (byte) GameSettings.GetOnlineColorIndex(),
                    };
                }
            }
            else
            {
                UpdateCharacterDataOnGameConfig(PlayerData.Value);
            }
        }

        public void SendInputs(FInputPacket Packet)
        {
            SyncPlayerInputsRPC(new FNetworkInputPacket() { Packet = Packet });
        }

        [Rpc(SendTo.NotOwner, Delivery = RpcDelivery.Unreliable)]
        private void SyncPlayerInputsRPC(FNetworkInputPacket InputData)
        {
            // Before our match has loaded (or after it ended) there is nothing to give this to. Inputs are sent again until
            // we confirm them, so nothing is lost
            (EHGameInstance.Instance.GameMode as EHNetworkedGameMode_DelayBased)?.OnInputPacketReceived(InputData.Packet);
        }

        public void SendFingerprint(FStateFingerprint Fingerprint)
        {
            SyncFingerprintRPC(Fingerprint);
        }

        [Rpc(SendTo.NotOwner, Delivery = RpcDelivery.Reliable)]
        private void SyncFingerprintRPC(FStateFingerprint Fingerprint)
        {
            (EHGameInstance.Instance.GameMode as EHNetworkedGameMode_DelayBased)?.OnFingerprintReceived(Fingerprint);
        }

        private void OnCharacterDataUpdate(FNetworkCharacterData OldCharacterData, FNetworkCharacterData NewCharacterData)
        {
            UpdateCharacterDataOnGameConfig(NewCharacterData);
        }

        private void UpdateCharacterDataOnGameConfig(FNetworkCharacterData CharacterData)
        {
            if (!CharacterData.IsValid()) return;
        
            IsPlayerDataSet = true;
            FPlayerMatchConfig[] PlayerMatchConfigs = EHGameInstance.Instance.GameConfig.PlayerConfigs;
            int PlayerIndex = CharacterData.PlayerId - 1;
            if (PlayerIndex < PlayerMatchConfigs.Length)
            {
                PlayerMatchConfigs[PlayerIndex].PlayerId = CharacterData.PlayerId;
                PlayerMatchConfigs[PlayerIndex].CharacterId = EHCharacterTable.GetCharacterIdByCharacterType(
                    (ECharacterType) CharacterData.CharacterId);
                PlayerMatchConfigs[PlayerIndex].ColorPalette = CharacterData.CharacterColor;
                EHControllerCollection ControllerCollection = EHGameInstance.Instance.ControllerCollection;
                PlayerMatchConfigs[PlayerIndex].CharacterController = IsLocalPlayer
                    ? ControllerCollection.PlayerController
                    : ControllerCollection.NetworkedController;
                // PlayerMatchConfigs[PlayerIndex].CharacterController = ControllerCollection.DefaultController;
                EHGameInstance.Instance.GameConfig.PlayerConfigs = PlayerMatchConfigs;
                if (!IsLocalPlayer)
                {
                    EHNetworkManager.Instance.SetPlayerDataReceived(CharacterData.PlayerId, true);
                }
            }
        }

        private float TimeOfSendPing;

        public void SendPingRequestToOpponent()
        {
            TimeOfSendPing = Time.time;
            SendRequestOpponentPingRPC();
        }


        [Rpc(SendTo.Owner, Delivery = RpcDelivery.Reliable)]
        private void SendRequestOpponentPingRPC()
        {

            bool isReady = EHGameInstance.Instance.GameMode != null &&
                           EHGameInstance.Instance.GameMode is EHNetworkedGameMode_DelayBased;
            if (isReady)
            {
                EHNetworkedGameMode_DelayBased DelayGameMode = (EHNetworkedGameMode_DelayBased)EHGameInstance.Instance.GameMode;
                isReady = DelayGameMode.IsBackgroundWorldReady;
            }
            SendReceivePingRequestToServerRPC(isReady);
        }

        [Rpc(SendTo.Server, Delivery = RpcDelivery.Reliable)]
        private void SendReceivePingRequestToServerRPC(bool IsGameModeReady)
        {
            float Ping = Time.time - TimeOfSendPing;
            EHNetworkedGameMode_DelayBased NetworkedGameMode = (EHNetworkedGameMode_DelayBased)EHGameInstance.Instance.GameMode;
            NetworkedGameMode.OnOpponentPingReceived(Ping, IsGameModeReady);
        }

        [Rpc(SendTo.Owner, Delivery = RpcDelivery.Reliable)]
        public void StartMatchRPC()
        {
            EHNetworkedGameMode_DelayBased NetworkedGameMode = (EHNetworkedGameMode_DelayBased)EHGameInstance.Instance.GameMode;
            NetworkedGameMode.SetNetworkedSyncState(ESyncState.Ready);
        }
    }
}