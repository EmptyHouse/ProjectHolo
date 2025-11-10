using EmptyHouseGames.ProjectHolo.Controllers;
using EmptyHouseGames.ProjectHolo.Managers;
using Unity.Netcode;
using UnityEngine;



namespace EmptyHouseGames.ProjectHolo.Network
{
    public class EHNetworkedGameMode : EHLocalGameMode
    {
        public EHBaseController ControllerPrefab;
        private EHNetworkedGameState NetworkedGameState;
        private EHGameSerializationManager SerializationManager;
        private byte CachedPlayerId;

        #region monobehaviour methods

        protected override void Awake()
        {
            base.Awake();
            NetworkManager.Singleton.OnConnectionEvent += OnConnectionEvent;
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

        public override void InitializeGameMode(FWorldSettings WorldSettings)
        {
            base.InitializeGameMode(WorldSettings);
            SerializationManager = new EHGameSerializationManager();
            SerializationManager.Initialize();
        }

        public override void PauseGame(int PlayerNum)
        {
            // Don't allow pausing during networked games
        }

        public override T InstantiateObject<T>(T Actor, FVector2 Position)
        {
            T NewActor = base.InstantiateObject(Actor, Position);
            foreach(ISerializable SerializableComponent in NewActor.GetComponentsInChildren<ISerializable>())
            {
                SerializationManager.AddSerializable(GameState.r_CurrentFrame, SerializableComponent);
            }
            return NewActor;
        }

        private void OnConnectionEvent(NetworkManager networkManger, ConnectionEventData connectionData)
        {
            switch (connectionData.EventType)
            {
                case ConnectionEvent.ClientConnected:
                    Debug.Log("Client Connected");
                    return;
                case ConnectionEvent.ClientDisconnected:
                    Debug.Log("Client Disconnected");
                    return;
                case ConnectionEvent.PeerConnected:
                    Debug.Log("Peer Connected");
                    return;
                case ConnectionEvent.PeerDisconnected:
                    Debug.Log("Peer Disconnected");
                    return;
            }
        }
    }
}

