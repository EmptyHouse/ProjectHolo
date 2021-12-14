using Photon.Bolt;
using UnityEngine;
using UnityEngine.Events;
using EmptyHouseGames.ProjectHolo.Core;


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
                return instance;
            }
        }

        #region manager events
        public UnityAction<EConnectionStatus> OnConnectionUpdate;
        #endregion manager events
        private static EHNetworkManager instance;
        private byte playerId;

        // Network Manager State
        private EConnectionStatus CurrentConnection;


        private void Awake()
        {
            instance = this;
            playerId = (byte)(BoltNetwork.IsServer ? 0 : 1);
        }
        #region event methods
        public override void OnEvent(PlayerInputEvent evnt)
        {
            Debug.LogWarning("PlayerInput: " + evnt.Input + "  PlayerId: " + evnt.PlayerId);
            if (evnt.PlayerId != this.playerId)
            {
                EHGameInstance.Instance.GameState.PlayerControllers[evnt.PlayerId].SetCurrentInputState((EHBaseController.EButtonInput)evnt.Input);
            }

        }

        public override void OnEvent(InputAck evnt)
        {
            base.OnEvent(evnt);
        }

        public override void OnEvent(SyncEvent evnt)
        {
            base.OnEvent(evnt);
        }

        public override void OnEvent(SyncReply evnt)
        {
            base.OnEvent(evnt);
        }

        public override void OnEvent(KeepAlive evnt)
        {
            base.OnEvent(evnt);
        }
        #endregion event methods

        #region send events
        public void SendPlayerInput(byte PlayerId, ushort ButtonInput)
        {
            PlayerInputEvent playerInput = PlayerInputEvent.Create(GlobalTargets.Everyone);
            playerInput.Input = ButtonInput;
            playerInput.PlayerId = this.playerId;
            playerInput.Send();
        }

        public void SendInputAckI()
        {

        }

        public void SendSyncRequest()
        {

        }
        #endregion send events
    }

    public struct FNetworkedControlState
    {
        public byte PlayerId;
        public ushort Frame;
        public ushort InputState;
    }
}

