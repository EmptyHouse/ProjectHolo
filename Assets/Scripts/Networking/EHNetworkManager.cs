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
        public List<FNetworkInput> LastSentInputs = new List<FNetworkInput>();
        #endregion member variables

        #region manager events
        public UnityAction<EConnectionStatus> OnConnectionUpdate;
        #endregion manager events
        private static EHNetworkManager instance;
        private const string InputChannelName = "Input";
        private const string InputAckChannelName = "InputAck";
        private static UdpChannelName InputChannel;
        private static UdpChannelName InputAckChannel;
        public ushort LastVerifiedFrame;

        // Rollback members
        private EHRollbackManager RollbackManager;
        
        // Network Manager State
        private EConnectionStatus CurrentConnection;


        private void Awake()
        {
            instance = this;
            RollbackManager = new EHRollbackManager();
            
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
            InputChannel = BoltNetwork.CreateStreamChannel(InputChannelName, UdpChannelMode.Unreliable, 1);
            InputAckChannel = BoltNetwork.CreateStreamChannel(InputAckChannelName, UdpChannelMode.Unreliable, 2);
        }
        #region event methods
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
                byte[] Inputs = new byte[data.Data[3]];
                ushort Frame = BitConverter.ToUInt16(FrameBytes, 0);
                for (int i = 0; i < Inputs.Length; ++i)
                {
                    Inputs[Inputs.Length - i - 1] = data.Data[i + 4];
                }
                OnInputEvent(PlayerId, Inputs, Frame);
                SendInputAck(FrameBytes);
            }
            else if (data.Channel.Equals(InputAckChannel))
            {
                OnInputAckEvent(data.Data);
            }
        }

        private void OnInputEvent(byte PlayerId, byte[] Inputs, int Frame)
        {
            EHBaseController NetworkedController = EHGameInstance.Instance.GameState.GetPlayerControllerByIndex(PlayerId);
            if (RollbackManager.RequiresRollback(PlayerId, Frame, Inputs, out int RollbackFrame))
            {
                RollbackManager.RollbackInputs(PlayerId, Frame, RollbackFrame, Inputs);
            }
            else
            {
                RollbackManager.ClearSerializedStatesAtFrame(Frame);
            }
        }

        private void OnInputAckEvent(byte[] FrameBytes)
        {
            ClearQueueAtFrame(BitConverter.ToUInt16(FrameBytes, 0));
        }
        #endregion event methods

        #region send events
        // Send the player input to other listening clients
        public void SendPlayerInput(byte PlayerId, byte ButtonInput, ushort Frame)
        {
            LastSentInputs.Add(new FNetworkInput()
            {
                Frame = Frame,
                Input = ButtonInput,
            });
            byte[] FrameBytes = BitConverter.GetBytes(Frame);
            byte[] InputStream = new byte[4 + LastSentInputs.Count];
            for (int i = 0; i < FrameBytes.Length; ++i)
            {
                InputStream[i] = FrameBytes[i];
            }
            InputStream[2] = PlayerId;
            InputStream[3] = (byte)LastSentInputs.Count;
            for (int i = LastSentInputs.Count - 1; i >= 0; --i)
            {
                InputStream[i + 4] = LastSentInputs[i].Input;
            }
            // May need to change this for spectators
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
            if (LastSentInputs.Count > 30)
            {
                CurrentConnection = EConnectionStatus.Disconnected;
                OnConnectionUpdate.Invoke(CurrentConnection);
            }
        }

        // Report that we have received an input to the player that sent it to us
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

        // Send a sync request to other clients to gather the expected frame delay between messages
        public void SendSyncRequest()
        {
            SyncEvent sync = SyncEvent.Create(GlobalTargets.Everyone);
            sync.Send();
        }
        #endregion send events

        // Clears the sent input queue at the frame specified
        private void ClearQueueAtFrame(ushort Frame)
        {
            while (LastSentInputs.Count > 0 && LastSentInputs[LastSentInputs.Count - 1].Frame <= Frame)
            {
                LastSentInputs.RemoveAt(LastSentInputs.Count - 1);
            }
        }
    }

    /// <summary>
    /// Structure for our networked input. 
    /// </summary>
    public struct FNetworkInput
    {
        public byte PlayerId;
        public ushort Frame;
        public byte Input;
    }
    
    /// <summary>
    /// Structure for our sync request. Send a sync request with a random key then divide the send time with the current time to get the
    /// expected frame delay
    /// </summary>
    public struct FSyncRequest
    {
        // Validate the sync request with a key
        public int RandomSyncKey;
        // Time in milliseconds that we sent our sync message
        public int LastSendTimeMilliseconds;
    }

}

