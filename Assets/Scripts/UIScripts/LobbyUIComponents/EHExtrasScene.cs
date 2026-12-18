using EmptyHouseGames.ProjectHolo.Library;
using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.UI.HUD;
using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.UI.Lobby
{
    /// <summary>
    /// The modes that aren't a match against someone: training, replays and later combo trials. The buttons sit in one
    /// row, left to right.
    /// </summary>
    public class EHExtrasScene : EHBaseScene
    {
        [Tooltip("Describes each button, in the same order as the selectable list")]
        [SerializeField] private FText[] OptionDescriptions;
        [SerializeField] private EHLocalizedTextComponent DescriptionText;
        [SerializeField] private EHSelectableUI ReplaysButton;

        /// <summary>
        /// Opens the replay list with the Replays button selected behind it, as if it had been pressed
        /// </summary>
        public void OpenReplayList()
        {
            SelectUIElement(SelectableUIList.IndexOf(ReplaysButton), true);
            OnReplaysPressed();
        }

        #region override methods
        public override void OnShowScene()
        {
            // The lobby buttons find their animator when they wake, which they must do before being deselected
            gameObject.SetActive(true);
            base.OnShowScene();
        }

        protected override void SelectUIElement(int SelectableIndex, bool ForceSelect = false)
        {
            base.SelectUIElement(SelectableIndex, ForceSelect);
            if (CurrentSelectableIndex >= 0 && CurrentSelectableIndex < OptionDescriptions.Length)
            {
                DescriptionText.SetText(OptionDescriptions[CurrentSelectableIndex]);
            }
        }

        public override void OnDirectionalInput(FVector2Int InputDirection, int Index)
        {
            if (InputDirection.X == 0) return;
            // Skips disabled buttons, giving up after one lap so it can't loop forever
            for (int Step = 1; Step <= SelectableUIList.Count; ++Step)
            {
                int Candidate = (CurrentSelectableIndex + InputDirection.X * Step + SelectableUIList.Count * Step) % SelectableUIList.Count;
                if (SelectableUIList[Candidate].GetIsDisabled()) continue;
                SelectUIElement(Candidate);
                return;
            }
        }

        public override void OnBackButtonPressed(bool IsDown, int Index)
        {
            base.OnBackButtonPressed(IsDown, Index);
            if (!IsDown) return;
            PopMe();
            AssociatedHUD.PlayAudio(EHBaseHUD.EAudioType.Cancel);
        }
        #endregion override methods

        #region button events
        public void OnTrainingPressed()
        {
            AssociatedHUD.PushScene("ControllerSelect");
            EHGameInstance.Instance.GameConfig.GameModeType = EGameModeType.Training;
        }

        public void OnReplaysPressed()
        {
            AssociatedHUD.PushScene("ReplayList");
        }
        #endregion button events
    }
}
