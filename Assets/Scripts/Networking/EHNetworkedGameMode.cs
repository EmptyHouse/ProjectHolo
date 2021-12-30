using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace EmptyHouseGames.ProjectHolo.Network
{
    public class EHNetworkedGameMode : EHMainGameOverseer
    {
        public EHBaseController ControllerPrefab;
        private EHNetworkedGameState NetworkedGameState;
        private EHGameSerializationManager SerializationManager;
        private byte CachedPlayerId;
        private List<FNetworkInput>[] FrameInputsByPlayerId = new List<FNetworkInput>[2];

        #region monobehaviour methods
        protected override void Awake()
        {

            // Swap controller for networked controls. Need a more elegant way to do this later....
            CachedPlayerId = (byte)(Photon.Bolt.BoltNetwork.IsServer ? 0 : 1);

            DebugGameConfig.PlayerConfigs[Photon.Bolt.BoltNetwork.IsServer ? 1 : 0].CharacterController = ControllerPrefab;
            NetworkedGameState = new EHNetworkedGameState();
            EHGameInstance.Instance.SetGameState(NetworkedGameState);
            base.Awake();
        }

        protected override void FixedUpdate()
        {
            if (NetworkedGameState.IsConnected())
            {
                // Save Our Game state each frame before applying our input
                SerializationManager.SaveGameState();
                base.FixedUpdate();
                // NEED TO FIX THIS
                EHPlayerController playerController = (EHPlayerController)EHGameInstance.Instance.GameState.GetPlayerControllerByIndex(CachedPlayerId);
                playerController.GetUpdatedButtonInput(out EHBaseController.EButtonInput ButtonInput);
                EHNetworkManager.Instance.SendPlayerInput(CachedPlayerId, (byte)ButtonInput);
            }
        }
        #endregion monobehaviour methods

        #region rollback functions

        public void RollBackFromFrame(ushort Frame)
        {

        }

        public void OnInputsReceived(byte PlayerId, byte[] Inputs, ushort FrameReceived)
        {
            EHBaseController NetworkedController = GameState.GetPlayerControllerByIndex(PlayerId);
            int StartFrame = FrameReceived - Inputs.Length + 1;
            int RollbackFrame;
            for (int i = 0; i < Inputs.Length; ++i)
            {
                RollbackFrame = StartFrame + i;
            }

        }
        #endregion rollback functions

        protected override void InitializeManagers()
        {
            base.InitializeManagers();
            SerializationManager = new EHGameSerializationManager();
            SerializationManager.Initialize();
        }
    }
}

