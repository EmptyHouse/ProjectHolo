using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

using EmptyHouseGames.ProjectHolo.Replay;
using EmptyHouseGames.ProjectHolo.UI.HUD;

namespace EmptyHouseGames.ProjectHolo.UI.Lobby
{
    /// <summary>
    /// Lists the replays saved on this device, newest first, so one can be watched or deleted. The folder is read again
    /// each time the list is shown. Replays from a version this one can't play are listed, but can't be selected.
    /// </summary>
    public class EHReplayListScene : EHBaseScene
    {
        [SerializeField] private EHReplayRow RowPrefab;
        [Tooltip("The visible part of the list. Rows outside it are hidden.")]
        [SerializeField] private RectTransform Viewport;
        [Tooltip("Holds the rows, laid out top to bottom. Moves up and down to scroll.")]
        [SerializeField] private VerticalLayoutGroup Content;
        [Tooltip("Shown when there are no replays to list")]
        [SerializeField] private GameObject EmptyMessage;
        [Tooltip("Opens over the list to ask before starting or deleting the selected replay")]
        [SerializeField] private EHReplayActionPopup ActionPopup;

        // The replay last played from the list. The main menu opens the list again after it, with that replay selected.
        private static string PlayedFilePath;

        // Kept between visits and reused, so opening the list doesn't make new rows each time
        private readonly List<EHReplayRow> Rows = new List<EHReplayRow>();
        private bool IsLeaving;

        /// <summary>
        /// True once, right after a replay started from the list has ended, so the main menu can open the list again
        /// </summary>
        public static bool ShouldReopenAfterReplay() => PlayedFilePath != null;

        #region override methods
        public override void OnShowScene()
        {
            IsLeaving = false;
            // The rows have to be awake and laid out before one is selected
            gameObject.SetActive(true);
            ShowEntries(EHReplayFileEntry.LoadFolder(EHReplayData.GetReplayFolder()));
            if (PlayedFilePath != null)
            {
                int PlayedIndex = SelectableUIList.FindIndex(Row => ((EHReplayRow)Row).Entry.FilePath == PlayedFilePath);
                if (PlayedIndex >= 0) CurrentSelectableIndex = PlayedIndex;
                PlayedFilePath = null;
            }
            base.OnShowScene();
        }

        public override void OnSubmitButtonPressed(bool IsDown, int Index)
        {
            if (!IsDown || IsLeaving) return;
            EHReplayRow Row = (EHReplayRow)GetCurrentlySelectedUI();
            if (!Row) return;
            if (!Row.Entry.IsReadable())
            {
                AssociatedHUD.PlayAudio(EHBaseHUD.EAudioType.Error);
                return;
            }
            AssociatedHUD.PlayAudio(EHBaseHUD.EAudioType.Submit);
            ActionPopup.AskToStart(this, Row.Entry);
        }

        // Delete, on the west face button or Tab. Files that can't be read can be deleted too.
        public override void OnResetDefaultsButtonPressed(bool IsDown, int Index)
        {
            base.OnResetDefaultsButtonPressed(IsDown, Index);
            if (!IsDown || IsLeaving) return;
            EHReplayRow Row = (EHReplayRow)GetCurrentlySelectedUI();
            if (!Row) return;
            AssociatedHUD.PlayAudio(EHBaseHUD.EAudioType.Submit);
            ActionPopup.AskToDelete(this, Row.Entry);
        }

        public override void OnDirectionalInput(FVector2Int InputDirection, int Index)
        {
            // With nothing to select, the base class would look for an enabled entry forever
            if (SelectableUIList.Count == 0 || InputDirection.Y == 0) return;
            base.OnDirectionalInput(InputDirection, Index);
        }

        protected override void SelectUIElement(int SelectableIndex, bool ForceSelect = false)
        {
            base.SelectUIElement(SelectableIndex, ForceSelect);
            ScrollToSelected();
        }

        public override void OnBackButtonPressed(bool IsDown, int Index)
        {
            base.OnBackButtonPressed(IsDown, Index);
            if (!IsDown || IsLeaving) return;
            PopMe();
            AssociatedHUD.PlayAudio(EHBaseHUD.EAudioType.Cancel);
        }
        #endregion override methods

        /// <summary>
        /// Leaves for the replay, and comes back to this list once it ends
        /// </summary>
        /// <returns>False if the replay can't be played, with the error sound played</returns>
        public bool PlayEntry(EHReplayFileEntry Entry)
        {
            if (!Entry.IsReadable())
            {
                AssociatedHUD.PlayAudio(EHBaseHUD.EAudioType.Error);
                return false;
            }
            // Set first, since playing leaves this scene
            PlayedFilePath = Entry.FilePath;
            IsLeaving = true;
            AssociatedHUD.PlayAudio(EHBaseHUD.EAudioType.Submit);
            if (!EHReplayGameMode.PlayReplay(Entry.Replay))
            {
                // A stage this version doesn't have
                PlayedFilePath = null;
                IsLeaving = false;
                AssociatedHUD.PlayAudio(EHBaseHUD.EAudioType.Error);
                return false;
            }
            return true;
        }

        private void ShowEntries(List<EHReplayFileEntry> Entries)
        {
            while (Rows.Count < Entries.Count)
            {
                Rows.Add(Instantiate(RowPrefab, Content.transform, false));
            }
            SelectableUIList = new List<EHSelectableUI>();
            for (int i = 0; i < Rows.Count; ++i)
            {
                bool IsUsed = i < Entries.Count;
                Rows[i].gameObject.SetActive(IsUsed);
                if (!IsUsed) continue;
                Rows[i].ShowEntry(i + 1, Entries[i]);
                // The row may have been the selected one before it was reused for this entry
                Rows[i].OnDeselected();
                if (!Entries[i].IsFromIncompatibleVersion()) SelectableUIList.Add(Rows[i]);
            }
            EmptyMessage.SetActive(Entries.Count == 0);
            if (CurrentSelectableIndex >= SelectableUIList.Count)
            {
                CurrentSelectableIndex = SelectableUIList.Count - 1;
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)Content.transform);
        }

        // Moves the list just enough to show the whole selected row
        private void ScrollToSelected()
        {
            EHSelectableUI Selected = GetCurrentlySelectedUI();
            if (!Selected) return;
            RectTransform ContentRect = (RectTransform)Content.transform;
            RectTransform Row = (RectTransform)Selected.transform;
            // Distances down from the top of the content
            float RowTop = -Row.anchoredPosition.y - Row.rect.height * (1 - Row.pivot.y);
            float RowBottom = RowTop + Row.rect.height;
            float Scroll = ContentRect.anchoredPosition.y;
            float ViewHeight = Viewport.rect.height;
            if (RowTop - Content.padding.top < Scroll)
            {
                Scroll = RowTop - Content.padding.top;
            }
            else if (RowBottom + Content.padding.bottom > Scroll + ViewHeight)
            {
                Scroll = RowBottom + Content.padding.bottom - ViewHeight;
            }
            if (Selected == SelectableUIList[SelectableUIList.Count - 1])
            {
                // Any rows below can't be selected, so show as many of them as fit
                float MaxScroll = ContentRect.rect.height - ViewHeight;
                Scroll = Mathf.Max(Scroll, Mathf.Min(MaxScroll, RowTop - Content.padding.top));
            }
            ContentRect.anchoredPosition = new Vector2(ContentRect.anchoredPosition.x, Mathf.Max(0, Scroll));
        }
    }
}
