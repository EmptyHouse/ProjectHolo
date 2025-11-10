using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.Controllers;
using EmptyHouseGames.ProjectHolo.DataTables;
using EmptyHouseGames.ProjectHolo.Managers;

using Unity.Netcode;
using UnityEngine;


namespace EmptyHouseGames.ProjectHolo.Network
{
    public struct FPlayerSerializedInputData : INetworkSerializable
    {
        public ushort LastInputFrame;
        public byte[] Inputs;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref LastInputFrame);
            serializer.SerializeValue(ref Inputs);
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
        private const int MaxAckDelay = 10;
        private bool IsPlayerDataSet;
        public NetworkVariable<FNetworkCharacterData> PlayerData = new NetworkVariable<FNetworkCharacterData>(writePerm: NetworkVariableWritePermission.Owner);
        public int LastSyncedFrame { get; private set; } = -1;
        public int LastAckedFrame { get; private set; }= -1;
        private byte[] CachedInputs;

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();   
            ResetInputData();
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

        private void ResetInputData()
        {
            if (IsOwner)
            {
                LastSyncedFrame = -1;
                LastAckedFrame = -1;
                CachedInputs = new byte[MaxAckDelay];
            }
        }

        public void AttemptSendInputs(ushort Frame, byte Input)
        {
            if (IsOwner)
            {
                LastSyncedFrame = Frame;
                int InputLength = LastSyncedFrame - LastAckedFrame;
                if (InputLength == 0) return;
                CachedInputs[InputLength - 1] = Input;
                byte[] InputsToSend = new byte[InputLength];
                for (int i = 0; i < InputLength; ++i)
                {
                    InputsToSend[i] = CachedInputs[i];
                }
                SyncPlayerInputsRPC(new FPlayerSerializedInputData()
                {
                    LastInputFrame = Frame,
                    Inputs =  InputsToSend
                });
            }
        }

        [Rpc(SendTo.NotOwner, Delivery = RpcDelivery.Unreliable)]
        public void SyncPlayerInputsRPC(FPlayerSerializedInputData InputData)
        {
            if (LastSyncedFrame < InputData.LastInputFrame)
            {
                EHNetworkedGameMode_DelayBased GameMode = (EHNetworkedGameMode_DelayBased) EHGameInstance.Instance.GameMode;
                LastSyncedFrame = InputData.LastInputFrame;
            
                EHNetworkedController NetworkedController = (EHNetworkedController)EHGameInstance.Instance.GameState.GetPlayerControllerByIndex(PlayerData.Value.PlayerId - 1);
                byte[] Inputs = InputData.Inputs;
                int StartFrame = InputData.LastInputFrame - GameMode.RoundFrameOffset - Inputs.Length + 1;
                bool RequiresRollBack =
                    !NetworkedController.VerifyControllerInput(StartFrame, InputData.Inputs, out int ConflictFrame);
           
                for (int i = 0; i < Inputs.Length; ++i)
                {
                    int FrameOverride = StartFrame + i;
                    if (FrameOverride >= 0) NetworkedController.AssignSyncedInputFromNetwork(FrameOverride, (EHBaseController.EButtonInput)Inputs[i]);
                }
            
                if (RequiresRollBack)
                {
                    GameMode.RollbackToFrame(ConflictFrame);
                }
                else
                {
                    GameMode.ClearSerializationFrames(LastSyncedFrame);
                }
            }
        
            SyncPlayerInputAckRPC(InputData.LastInputFrame);
        }

        [Rpc(SendTo.Owner, Delivery = RpcDelivery.Unreliable)]
        public void SyncPlayerInputAckRPC(ushort LastReceivedFrame)
        {
            if (LastAckedFrame >= LastReceivedFrame)
            {
                return;
            }
            if (LastReceivedFrame > LastSyncedFrame)
            {
                Debug.LogError($"LastAcked: {LastReceivedFrame} is Greater than Last Synced{LastSyncedFrame}. This should never happen");
            }
            int PreviousAckedFrame = LastAckedFrame;
            LastAckedFrame = LastReceivedFrame;
            int NewInputLength = LastSyncedFrame - LastAckedFrame;
            for (int i = 0; i < NewInputLength; ++i)
            {
                CachedInputs[i] = CachedInputs[LastAckedFrame - PreviousAckedFrame + i];
            }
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