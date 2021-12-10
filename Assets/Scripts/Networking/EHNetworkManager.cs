using HouraiTeahouse.Attributes;
using HouraiTeahouse.Networking;
using HouraiTeahouse.FantasyCrescendo;

using System;
using System.Threading.Tasks;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Photon.Bolt.Matchmaking;
using UnityEngine.InputSystem;
using Photon.Bolt;

namespace EmptyHouseGames.ProjectHolo.Networking
{
    public enum ENetworkedEvent : byte
    {

    }


    public enum EConnectionStatus
    {
        Connecting,
        Connected,
        Disconnected,
    }

    //public struct ConnectionStats : Imer<ConnectionStats>
    //{

    //}

    public class EHNetworkManager : MonoBehaviour
    {
        public short ButtonInput;

        private void Awake()
        {
            //PhotonNetwork.SerializationRate = 60;
        }

        public void OnPhotonEventReceived()
        {

        }

        private void Update()
        {
            if (Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                ButtonInput++;
            }
            if (Keyboard.current.spaceKey.wasReleasedThisFrame)
            {
                ButtonInput++;
            }
        }
    }
}

