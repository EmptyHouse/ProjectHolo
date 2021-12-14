using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace EmptyHouseGames.ProjectHolo.Network
{
    public class EHNetworkedGameMode : EHMainGameOverseer
    {
        public EHBaseController ControllerPrefab;
        private EHNetworkedGameState NetworkedGameState;

        #region monobehaviour methods
        protected override void Awake()
        {
            // Swap controller for networked controls. Need a more elegant way to do this later....
            DebugGameConfig.PlayerConfigs[Photon.Bolt.BoltNetwork.IsServer ? 1 : 0].CharacterController = ControllerPrefab;
            NetworkedGameState = new EHNetworkedGameState();
            EHGameInstance.Instance.SetGameState(NetworkedGameState);

            base.Awake();
        }

        protected override void Update()
        {
            if (NetworkedGameState.IsConnected())
            {
                base.Update();
            }
        }
        #endregion monobehaviour methods

    }
}

