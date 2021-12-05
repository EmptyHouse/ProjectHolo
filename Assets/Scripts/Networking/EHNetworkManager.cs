using HouraiTeahouse.Attributes;
using HouraiTeahouse.Networking;
using HouraiTeahouse.FantasyCrescendo;

using System;
using System.Threading.Tasks;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;


namespace EmptyHouseGames.ProjectHolo.Networking
{
    public enum EConnectionStatus
    {
        Connecting,
        Connected,
        Disconnected,
    }

    //public struct ConnectionStats : Imer<ConnectionStats>
    //{

    //}

    public class EHNetworkManager : EHBaseGameManager
    {

    }

    public class NetworkHost : IDisposable
    {
        public void Dispose()
        {
            throw new NotImplementedException();
        }
    }

    public interface INetworkServer : IDisposable
    {
    }

    public class NetworkClientPlayer
    {

    }

    public class NetworkConnection
    {
        private readonly TaskCompletionSource<object> connectedTask;
        public readonly int Id;
        public EConnectionStatus ConnectionStatus { get; private set; }
    }
}

