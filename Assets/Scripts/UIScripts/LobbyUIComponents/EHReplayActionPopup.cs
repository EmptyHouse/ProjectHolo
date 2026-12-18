using System;
using System.IO;
using TMPro;
using UnityEngine;

using EmptyHouseGames.ProjectHolo.Library;
using EmptyHouseGames.ProjectHolo.Replay;
using EmptyHouseGames.ProjectHolo.UI.HUD;
using EmptyHouseGames.ProjectHolo.UI.Shared;

namespace EmptyHouseGames.ProjectHolo.UI.Lobby
{
    /// <summary>
    /// Opens over the replay list to ask Yes or No: whether to start the selected replay, or whether to delete it.
    /// Starting has Yes selected. Deleting has No selected, since the file is gone for good.
    /// </summary>
    public class EHReplayActionPopup : EHBaseScene
    {
        private enum EQuestion
        {
            Start,
            Delete,
        }

        [SerializeField] private TMP_Text FileNameText;
        [Tooltip("The question, or why it couldn't be done")]
        [SerializeField] private EHLocalizedTextComponent MessageText;
        [SerializeField] private EHButton YesButton;
        [SerializeField] private EHButton NoButton;

        private readonly FText StartAskId = "Rpl_StartAsk";
        private readonly FText DeleteAskId = "Rpl_DelAsk";
        private readonly FText CantPlayId = "Rpl_CantPlay";
        private readonly FText DeleteFailedId = "Rpl_DelFail";

        private EHReplayListScene List;
        private EHReplayFileEntry Entry;
        private EQuestion Question;
        private bool IsLeaving;

        public void AskToStart(EHReplayListScene List, EHReplayFileEntry Entry) => Open(List, Entry, EQuestion.Start);

        public void AskToDelete(EHReplayListScene List, EHReplayFileEntry Entry) => Open(List, Entry, EQuestion.Delete);

        #region override methods
        public override void OnShowScene()
        {
            IsLeaving = false;
            // The buttons have to be awake before they are selected
            gameObject.SetActive(true);
            FileNameText.text = Entry.GetFileName();
            MessageText.SetText(Question == EQuestion.Start ? StartAskId : DeleteAskId);
            CurrentSelectableIndex = SelectableUIList.IndexOf(Question == EQuestion.Start ? YesButton : NoButton);
            base.OnShowScene();
        }

        public override void OnSubmitButtonPressed(bool IsDown, int Index)
        {
            if (IsLeaving) return;
            base.OnSubmitButtonPressed(IsDown, Index);
        }

        public override void OnDirectionalInput(FVector2Int InputDirection, int Index)
        {
            if (IsLeaving || InputDirection.Y == 0) return;
            base.OnDirectionalInput(InputDirection, Index);
        }

        public override void OnBackButtonPressed(bool IsDown, int Index)
        {
            base.OnBackButtonPressed(IsDown, Index);
            if (!IsDown || IsLeaving) return;
            AssociatedHUD.PlayAudio(EHBaseHUD.EAudioType.Cancel);
            PopMe();
        }
        #endregion override methods

        #region button events
        public void OnYesPressed()
        {
            if (Question == EQuestion.Start)
            {
                StartReplay();
            }
            else
            {
                DeleteReplay();
            }
        }

        public void OnNoPressed() => PopMe();
        #endregion button events

        private void Open(EHReplayListScene List, EHReplayFileEntry Entry, EQuestion Question)
        {
            this.List = List;
            this.Entry = Entry;
            this.Question = Question;
            // Not in the HUD's scene table, and asleep until first shown, so it finds its HUD here
            if (!AssociatedHUD) AssociatedHUD = GetComponentInParent<EHBaseHUD>(true);
            AssociatedHUD.PushScene(this);
        }

        private void StartReplay()
        {
            if (List.PlayEntry(Entry))
            {
                IsLeaving = true;
                return;
            }
            // A stage this version doesn't have
            MessageText.SetText(CantPlayId);
        }

        private void DeleteReplay()
        {
            try
            {
                File.Delete(Entry.FilePath);
            }
            catch (Exception Error) when (Error is IOException || Error is UnauthorizedAccessException)
            {
                Debug.LogWarning($"Can't delete the replay {Entry.FilePath}: {Error.Message}");
                AssociatedHUD.PlayAudio(EHBaseHUD.EAudioType.Error);
                MessageText.SetText(DeleteFailedId);
                return;
            }
            // The list reads the folder again when it shows, so the replay drops out of it
            PopMe();
        }
    }
}
