using EmptyHouseGames.ProjectHolo.UI.Shared;

namespace EmptyHouseGames.ProjectHolo.UI.Lobby
{
    public class EHLobbyNode : EHButton
    {
        public FLobbyInfo CachedLobbyInfo;

        #region monobehaviour methods
        private void Awake()
        {
        
        }
        #endregion monobehaviour methods

        #region input functions
        public void OnSelectNode()
        {

        }
        #endregion input functions
    }

    public struct FLobbyInfo
    {
        public string LobbyHost;
        public string LobbyAddress;
    }
}
