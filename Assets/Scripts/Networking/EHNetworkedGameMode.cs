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

        #region monobehaviour methods
        protected override void Awake()
        {
            // Swap controller for networked controls. Need a more elegant way to do this later....
            CachedPlayerId = (byte)(Photon.Bolt.BoltNetwork.IsServer ? 0 : 1);

            EHGameInstance.Instance.GameConfig.PlayerConfigs[Photon.Bolt.BoltNetwork.IsServer ? 1 : 0].CharacterController = ControllerPrefab;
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
                EHNetworkManager.Instance.SendPlayerInput(CachedPlayerId, (byte)ButtonInput, (ushort)(GameState.CurrentFrame - 1));// Input we are sending is from the previous frame
            }
        }
        #endregion monobehaviour methods

        public void ReloadStateAtFrame(int FrameToReload)
        {
            SerializationManager.ReloadSavedGameStateAtFrame(FrameToReload);
        }

        public void ClearStatesAtFrame(int FrameToClear)
        {
            SerializationManager.ClearStatesAtFrame(FrameToClear);
        }

        protected override void InitializeManagers()
        {
            base.InitializeManagers();
            SerializationManager = new EHGameSerializationManager();
            SerializationManager.Initialize();
        }
    }
}

