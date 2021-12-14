using Photon.Bolt;
using UnityEngine;
using UnityEngine.Events;
using EmptyHouseGames.ProjectHolo.Core;


namespace EmptyHouseGames.ProjectHolo.Network
{
    public enum EConnectionStatus
    {
        Waiting,
        Connected,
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

        private void Awake()
        {
            instance = this;
            playerId = (byte)(BoltNetwork.IsServer ? 0 : 1);
        }
        #region override methods
        public override void OnEvent(PlayerInputEvent evnt)
        {
            Debug.LogWarning("PlayerInput: " + evnt.Input + "  PlayerId: " + evnt.PlayerId);
            if (evnt.PlayerId != this.playerId)
            {
                EHGameInstance.Instance.GameState.PlayerControllers[evnt.PlayerId].SetCurrentInputState((EHBaseController.EButtonInput)evnt.Input);
            }

        }

        public void SendPlayerInput(byte PlayerId, ushort ButtonInput)
        {
            PlayerInputEvent playerInput = PlayerInputEvent.Create(GlobalTargets.Everyone);
            playerInput.Input = ButtonInput;
            playerInput.PlayerId = this.playerId;
            playerInput.Send();
        }
        #endregion override methods
    }

    public struct FNetworkedControlState
    {
        public byte PlayerId;
        public ushort Frame;
        public ushort InputState;
    }
}

