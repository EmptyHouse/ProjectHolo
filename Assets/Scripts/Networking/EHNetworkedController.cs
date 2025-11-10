using EmptyHouseGames.ProjectHolo.Controllers;

namespace EmptyHouseGames.ProjectHolo.Network
{
    public class EHNetworkedController : EHBaseController
    {
        private int LastUpdatedFrame = -1;
        private EButtonInput LastUpdatedInput;
        
        public override void TickInput()
        {
            if (LastUpdatedFrame >= CurrentFrame) return;
            AssignTrueButtonInputAtFrame(CurrentFrame, LastUpdatedInput);
        }

        public void AssignSyncedInputFromNetwork(int GameFrame, EButtonInput ButtonInput)
        {
            AssignTrueButtonInputAtFrame(GameFrame, ButtonInput);

            if (LastUpdatedFrame >= GameFrame) return;
            if (ButtonInput != LastUpdatedInput) 
                EHDebugUI.Instance.PrintMessage($"Updating Input {ButtonInput.ToString()} Frame: {GameFrame.ToString()}", 1f);
            LastUpdatedFrame = GameFrame;
            LastUpdatedInput = ButtonInput;
            int CountToUpdate = CurrentFrame - (GameFrame);
            for (int i = 0; i < CountToUpdate; ++i)
            {
                AssignTrueButtonInputAtFrame(GameFrame + i, ButtonInput);
            }
        }
    }
}