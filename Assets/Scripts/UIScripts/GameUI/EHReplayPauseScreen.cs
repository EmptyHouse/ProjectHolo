using System.Collections;
using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.Replay;
using EmptyHouseGames.ProjectHolo.UI.HUD;
using EmptyHouseGames.ProjectHolo.UI.Shared;
using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.UI.Game
{
    /// <summary>
    /// The pause menu of a replay: resume, watch it again from the start, or leave. Opened with Start / Enter from the
    /// replay controls. The replay is paused while it is open, and goes back to how it was (playing or paused) on resume.
    /// Any device can use it.
    /// </summary>
    public class EHReplayPauseScreen : EHBaseScene
    {
        [SerializeField] private RectTransform PauseCursor;

        private EHReplayGameMode GameMode;
        private EHUIOverlay Overlay;
        private bool WasPlaybackPaused;
        // The press that opened the menu must not also close it
        private bool CanTakeInput;
        private bool IsClosing;

        protected override void Awake()
        {
            // The prefab starts inactive, so this first runs inside OnShowScene: don't hide it here
            base.Awake();
            Overlay = GetComponentInParent<EHUIOverlay>();
        }

        #region override methods
        public override void OnShowScene()
        {
            base.OnShowScene();
            GameMode = (EHReplayGameMode)EHGameInstance.Instance.GameMode;
            WasPlaybackPaused = GameMode.IsPlaybackPaused();
            GameMode.SetPlaybackPaused(true);
            IsClosing = false;
            CanTakeInput = false;
            StartCoroutine(TakeInputAfterOneFrame());
            AssociatedHUD.PlayAudio(EHBaseHUD.EAudioType.Submit);
            if (Overlay) Overlay.SetUnderlayImageVisible(true);
        }

        public override void OnHideScene()
        {
            base.OnHideScene();
            AssociatedHUD.PlayAudio(EHBaseHUD.EAudioType.Cancel);
            if (Overlay) Overlay.SetUnderlayImageVisible(false);
        }

        public override void OnSubmitButtonPressed(bool IsDown, int Index)
        {
            if (!CanTakeInput || IsClosing) return;
            base.OnSubmitButtonPressed(IsDown, Index);
        }

        public override void OnBackButtonPressed(bool IsDown, int Index)
        {
            if (!CanTakeInput) return;
            OnResumePressed();
        }

        public override void OnConfirmButtonPressed(bool IsDown, int Index)
        {
            if (!CanTakeInput) return;
            OnResumePressed();
        }

        public override void OnDirectionalInput(FVector2Int InputDirection, int Index)
        {
            if (IsClosing) return;
            base.OnDirectionalInput(InputDirection, Index);
        }

        protected override void SelectUIElement(int SelectableIndex, bool ForceSelect = false)
        {
            base.SelectUIElement(SelectableIndex, ForceSelect);
            EHSelectableUI CurrentUI = GetCurrentlySelectedUI();
            if (CurrentUI) PauseCursor.position = CurrentUI.transform.position;
        }
        #endregion override methods

        #region button events
        public void OnResumePressed()
        {
            if (IsClosing) return;
            IsClosing = true;
            StartCoroutine(ResumeAfterOneFrame());
        }

        public void OnRestartPressed()
        {
            if (IsClosing) return;
            IsClosing = true;
            EHReplayGameMode.RestartReplay();
        }

        public void OnQuitPressed()
        {
            if (IsClosing) return;
            IsClosing = true;
            // Where a replay goes when it ends by itself
            GameMode.ReturnToLobbyAfterMatchEnd();
        }
        #endregion button events

        // A frame later, so the button that closed the menu isn't also read by the replay controls
        private IEnumerator ResumeAfterOneFrame()
        {
            yield return null;
            PopMe();
            GameMode.SetPlaybackPaused(WasPlaybackPaused);
        }

        private IEnumerator TakeInputAfterOneFrame()
        {
            yield return null;
            CanTakeInput = true;
        }
    }
}
