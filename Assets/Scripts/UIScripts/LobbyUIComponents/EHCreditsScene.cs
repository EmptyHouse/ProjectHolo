using EmptyHouseGames.ProjectHolo.UI.HUD;

namespace EmptyHouseGames.ProjectHolo.UI.Lobby
{
    public class EHCreditsScene : EHBaseScene
    {
        public override void OnBackButtonPressed(bool IsDown, int Index)
        {
            base.OnBackButtonPressed(IsDown, Index);
            PopMe();
        }

        public override void OnCreditsButtonPressed(bool isDown, int Index)
        {
            base.OnCreditsButtonPressed(isDown, Index);
            PopMe();
        }
    }
}

