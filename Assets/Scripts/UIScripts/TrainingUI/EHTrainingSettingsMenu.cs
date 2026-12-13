using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.UI.Lobby;
using EmptyHouseGames.ProjectHolo.UI.Shared.Settings;

namespace EmptyHouseGames.ProjectHolo.UI.Training
{
    public class EHTrainingSettingsMenu : EHSettingsMenu
    {
        public override void OnBackButtonPressed(bool IsDown, int Index)
        {
            base.OnBackButtonPressed(IsDown, Index);
            foreach (EHSelectableUI SelectableUI in SelectableUIList)
            {
                ((EHSelectableSettingsUI)SelectableUI).SaveValue();
            }

            EHGameUserSettings Settings = EHGameInstance.Instance.GetGameUserSettings();
            Settings.OnTrainingOptionsChanged?.Invoke();
        }

        public override void SaveOnAcceptButtonPressed()
        {
            // Don't Save on Accept
        }
    }

}
