using Photon.Bolt;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using EmptyHouseGames.ProjectHolo.Core;
using UdpKit;
using System;

namespace EmptyHouseGames.ProjectHolo.Network
{
    public enum EConnectionStatus
    {
        Syncing,
        Synchoronized,
        Running,
        Disconnected,
    }

    

    public class EHNetworkManager : GlobalEventListener
    {
        public static EHNetworkManager Instance
        {
            get
            {
                if (!instance)
                {
                    instance = GameObject.FindObjectOfType<EHNetworkManager>();
                }
                return instance;
            }
        }

        #region member variables
        public List<FNetworkInput> LastSendInputs = new List<FNetworkInput>();
        #endregion member variables

        #region manager events
        public UnityAction<EConnectionStatus> OnConnectionUpdate;
        #endregion manager events
        private static EHNetworkManager instance;
        private const string InputChannelName = "Input";
        private const string InputAckChannelName = "InputAck";
        private static UdpChannelName InputChannel;
        private static UdpChannelName InputAckChannel;
        private byte playerId;
        private BoltConnection LocalConnection;

        // Network Manager State
        private EConnectionStatus CurrentConnection;


        private void Awake()
        {
            instance = this;
            playerId = (byte)(BoltNetwork.IsServer ? 0 : 1);
            
        }

        private void Start()
        {
            SendSyncRequest();
        }

        private float TimeUntilNextRequest = 5;

        private void Update()
        {
            if (CurrentConnection != EConnectionStatus.Running && (TimeUntilNextRequest -= Time.unscaledDeltaTime) < 0)
            {
                TimeUntilNextRequest = 5;
                SendSyncRequest();
            }
        }

        public override void BoltStartBegin()
        {
        }

        public static void InitializeInputChannel()
        {
            InputChannel = BoltNetwork.CreateStreamChannel(InputChannelName, UdpKit.UdpChannelMode.Unreliable, 1);
            InputAckChannel = BoltNetwork.CreateStreamChannel(InputAckChannelName, UdpChannelMode.Unreliable, 2);
        }
        #region event methods
        public override void OnEvent(PlayerInputEvent evnt)
        {
            Debug.LogWarning("PlayerInput: " + evnt.Input + "  PlayerId: " + evnt.PlayerId);
            if (!evnt.FromSelf)
            {
                EHGameInstance.Instance.GameState.PlayerControllers[evnt.PlayerId].SetCurrentInputState((EHBaseController.EButtonInput)evnt.Input);
            }
        }

        

        public override void OnEvent(SyncEvent evnt)
        {
            if (!evnt.FromSelf)
            {
                if (CurrentConnection != EConnectionStatus.Running)
                {
                    SendSyncRequest();
                }
                CurrentConnection = EConnectionStatus.Running;
                OnConnectionUpdate?.Invoke(CurrentConnection);
            }
        }

        public override void OnEvent(SyncReply evnt)
        {
            base.OnEvent(evnt);
        }

        public override void StreamDataReceived(BoltConnection connection, UdpStreamData data)
        {
            if (data.Channel.Equals(InputChannel))
            {
                byte[] FrameBytes = new byte[2];
                FrameBytes[0] = data.Data[0];
                FrameBytes[1] = data.Data[1];
                byte PlayerId = data.Data[2]; ;
                byte Input = data.Data[4];
                EHDebug.DebugPrintByteArray(data.Data);
                OnInputEvent(PlayerId, Input);
                SendInputAck(FrameBytes);
            }
            else if (data.Channel.Equals(InputAckChannel))
            {
                OnInputAckEvent(data.Data);
            }
        }

        private void OnInputEvent(byte PlayerId, byte Input)
        {
            EHGameInstance.Instance.GameState.GetPlayerControllerByIndex(PlayerId).SetCurrentInputState((EHBaseController.EButtonInput)Input);
        }

        private void OnInputAckEvent(byte[] FrameBytes)
        {
            ClearQueueAtFrame(BitConverter.ToUInt16(FrameBytes, 0));
        }
        #endregion event methods

        #region send events
        public void SendPlayerInput(byte PlayerId, byte ButtonInput)
        {
            ushort Frame = EHGameInstance.Instance.GameState.CurrentFrame;
            LastSendInputs.Add(new FNetworkInput()
            {
                Frame = Frame,
                Input = ButtonInput,
            });
            byte[] FrameBytes = BitConverter.GetBytes(Frame);
            byte[] InputStream = new byte[4 + LastSendInputs.Count];
            for (int i = 0; i < FrameBytes.Length; ++i)
            {
                InputStream[i] = FrameBytes[i];
            }
            InputStream[2] = PlayerId;
            InputStream[3] = (byte)LastSendInputs.Count;
            for (int i = LastSendInputs.Count - 1; i >= 0; --i)
            {
                InputStream[i + 4] = LastSendInputs[i].Input;
            }
            if (BoltNetwork.IsClient)
            {
                BoltNetwork.Server.StreamBytes(InputChannel, InputStream);
            }
            else
            {
                foreach (BoltConnection connection in BoltNetwork.Clients)
                {
                    connection.StreamBytes(InputChannel, InputStream);
                }
            }
        }

        public void SendInputAck(byte[] FrameBytes)
        {
            if (BoltNetwork.IsClient)
            {

                BoltNetwork.Server.StreamBytes(InputAckChannel, FrameBytes);
            }
            else
            {
                foreach (BoltConnection connection in BoltNetwork.Clients)
                {
                    connection.StreamBytes(InputAckChannel, FrameBytes);
                }
            }
        }

        public void SendSyncRequest()
        {
            SyncEvent sync = SyncEvent.Create(GlobalTargets.Everyone);
            sync.Send();
        }
        #endregion send events

        private void ClearQueueAtFrame(ushort Frame)
        {
            while (LastSendInputs.Count > 0 && LastSendInputs[LastSendInputs.Count - 1].Frame <= Frame)
            {
                LastSendInputs.RemoveAt(LastSendInputs.Count - 1);
            }
        }

        #region Helper functions
        #endregion helper functions
    }

    public struct FNetworkedControlState
    {
        public byte PlayerId;
        public ushort Frame;
        public ushort InputState;
    }

    public struct FNetworkInput
    {
        public ushort Frame;
        public byte Input;
    }
    
    public struct FSyncRequest
    {
        public int RandomSync;
        public int LastSendTimeMilliseconds;
    }
}

