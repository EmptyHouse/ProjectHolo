using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

using EmptyHouseGames.ProjectHolo.Library;
using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.UI.CharacterSelect;
using EmptyHouseGames.ProjectHolo.UI.HUD;
using EmptyHouseGames.ProjectHolo.UI.Shared;

namespace EmptyHouseGames.ProjectHolo.UI.Game
{
    /// <summary>
    /// The menu shown after the win pose. A local match waits here until someone picks where to go next. An online
    /// match only offers to save the replay or leave, and leaves by itself when the time runs out.
    /// </summary>
    public class EHEndMatchScene : EHBaseScene
    {
        private const float FadeSeconds = 1;

        [SerializeField] private RectTransform Cursor;
        [SerializeField] private EHButton SaveReplayButton;
        [Tooltip("Top to bottom")]
        [SerializeField] private EHButton[] LocalButtons;
        [Tooltip("Top to bottom")]
        [SerializeField] private EHButton[] OnlineButtons;

        [Header("Online")]
        [Tooltip("Only shown online")]
        [SerializeField] private EHLocalizedTextComponent TimeRemainingText;
        [Tooltip("Seconds before an online match leaves by itself")]
        [SerializeField] private float OnlineTimeLimit = 10;

        [Tooltip("Seconds before the menu takes inputs, so buttons still being mashed from the match don't pick something")]
        [SerializeField] private float InputDelay = .5f;

        [Header("Save Replay Text")]
        [SerializeField] private Color SaveReplayColor = Color.white;
        [Tooltip("Once the replay is saved and the button can't be selected anymore")]
        [SerializeField] private Color ReplaySavedColor = new Color(.35f, .35f, .35f);

        private readonly FText TimeRemainingId = "End_TimeLeft";
        private readonly FText SaveReplayId = "End_SavRpl";
        private readonly FText ReplaySavedId = "End_RplSaved";
        private readonly FText ReplayFailedId = "End_RplFail";

        private EHLocalGameMode GameMode;
        private bool IsOnline;
        private bool IsReplaySaved;
        private bool IsLeaving;
        private float TimeShown;
        // The menu ignores inputs until TimeShown reaches this
        private float InputStartTime;
        private int ShownSecondsRemaining;

        #region monobehaviour methods
        private void Update()
        {
            // Real time, so it also runs out while the game is slowed down
            TimeShown += Time.unscaledDeltaTime;
            if (!IsOnline || IsLeaving) return;
            UpdateTimeRemainingText();
            if (TimeShown >= OnlineTimeLimit) OnLeavePressed();
        }
        #endregion monobehaviour methods

        #region override methods
        public override void OnShowScene()
        {
            GameMode = (EHLocalGameMode)EHGameInstance.Instance.GameMode;
            IsOnline = GameMode.IsOnlineMatch();
            IsReplaySaved = false;
            TimeShown = 0;
            InputStartTime = InputDelay;
            ShownSecondsRemaining = -1;
            // Before the buttons are laid out, which does nothing on an inactive object
            gameObject.SetActive(true);
            ShowButtons(IsOnline ? OnlineButtons : LocalButtons);
            SaveReplayButton.SetButtonText(SaveReplayId);
            SaveReplayButton.SetButtonTextColor(SaveReplayColor);
            TimeRemainingText.gameObject.SetActive(IsOnline);

            base.OnShowScene();
            // Either player can use the menu
            AssociatedHUD.UninitializeAllPlayerDevices();
            AssociatedHUD.InitializePlayerDevices(EHGameInstance.GetAllValidDevices());
        }

        public override void OnDirectionalInput(FVector2Int InputDirection, int Index)
        {
            if (!CanTakeInput()) return;
            base.OnDirectionalInput(InputDirection, Index);
        }

        public override void OnSubmitButtonPressed(bool IsDown, int Index)
        {
            if (!CanTakeInput()) return;
            base.OnSubmitButtonPressed(IsDown, Index);
        }

        protected override void SelectUIElement(int SelectableIndex, bool ForceSelect = false)
        {
            base.SelectUIElement(SelectableIndex, ForceSelect);
            Cursor.position = GetCurrentlySelectedUI().transform.position;
        }
        #endregion override methods

        #region button events
        public void OnRematchPressed() => Leave(GameMode.Rematch);

        public void OnCharacterSelectPressed() => Leave(GameMode.ReturnToLobbyAfterMatchEnd);

        public void OnStageSelectPressed()
        {
            Leave(() =>
            {
                EHCharacterSelectScene.OpenStageSelectNext();
                GameMode.ReturnToLobbyAfterMatchEnd();
            });
        }

        public void OnSaveReplayPressed()
        {
            if (IsReplaySaved) return;
            IsReplaySaved = GameMode.SaveReplay();
            SaveReplayButton.SetButtonText(IsReplaySaved ? ReplaySavedId : ReplayFailedId);
            if (IsReplaySaved) DisableSaveReplayButton();
        }

        public void OnLeavePressed() => Leave(GameMode.ReturnToLobbyAfterMatchEnd);
        #endregion button events

        private bool CanTakeInput() => !IsLeaving && TimeShown >= InputStartTime;

        // The button stays visible, but the cursor skips it and goes back to the first button that's left
        private void DisableSaveReplayButton()
        {
            SaveReplayButton.SetButtonTextColor(ReplaySavedColor);
            SaveReplayButton.OnDeselected();
            SelectableUIList.Remove(SaveReplayButton);
            CurrentSelectableIndex = -1;
            SelectUIElement(0, true);
            // So pressing save twice doesn't also press the button the cursor moved to
            InputStartTime = TimeShown + InputDelay;
        }

        private void ShowButtons(EHButton[] Buttons)
        {
            foreach (EHButton Button in LocalButtons) Button.gameObject.SetActive(false);
            foreach (EHButton Button in OnlineButtons) Button.gameObject.SetActive(false);
            foreach (EHButton Button in Buttons) Button.gameObject.SetActive(true);
            SelectableUIList = new List<EHSelectableUI>(Buttons);
            CurrentSelectableIndex = 0;
            // The cursor is placed on the selected button right away, so the buttons have to be in their places
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)Buttons[0].transform.parent);
        }

        private void UpdateTimeRemainingText()
        {
            int SecondsRemaining = Mathf.Max(0, Mathf.CeilToInt(OnlineTimeLimit - TimeShown));
            if (SecondsRemaining == ShownSecondsRemaining) return;
            ShownSecondsRemaining = SecondsRemaining;
            TimeRemainingText.SetTextWithParams(TimeRemainingId, SecondsRemaining);
        }

        private void Leave(Action LoadNextLevel)
        {
            if (IsLeaving) return;
            IsLeaving = true;
            StartCoroutine(LeaveAfterFade(LoadNextLevel));
        }

        private IEnumerator LeaveAfterFade(Action LoadNextLevel)
        {
            GetComponentInParent<EHUIOverlay>().GetFadeInUI().FadeIn(FadeSeconds);
            yield return new WaitForSecondsRealtime(FadeSeconds);
            LoadNextLevel();
        }
    }
}
