using EmptyHouseGames.ProjectHolo.Network;
using EmptyHouseGames.ProjectHolo.UI.HUD;

namespace EmptyHouseGames.ProjectHolo.UI.Networked
{
    public class EHNetworkWaitingForMatch : EHBaseScene
    {
        public override void OnBackButtonPressed(bool IsDown, int Index)
        {
            base.OnBackButtonPressed(IsDown, Index);
            EHMatchmakingService.LeaveLobby();
            PopMe();
        }
    }
}

