using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.Network
{
    public class EHNetworkedGameState : EHGameState
    {


        public EConnectionStatus ConnectionState { get; private set; } = EConnectionStatus.Disconnected;

        public override void Initialize()
        {
            base.Initialize();
            EHNetworkManager.Instance.OnConnectionUpdate += OnConnectionUpdated;
        }

        private void OnConnectionUpdated(EConnectionStatus ConnectionStatus)
        {
            this.ConnectionState = ConnectionStatus;
        }

        public bool IsConnected()
        {
            return ConnectionState == EConnectionStatus.Running;
        }
    }
}

