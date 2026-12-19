using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.UI.Game;
using TMPro;
using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.UI.HUD
{
    /// <summary>
    /// The in-match HUD. Health, meter, burst, rounds, timer, combo counter, notices and the super cinematic bars are
    /// views of the game state: they are redrawn from it after every real frame and after a rollback, and have no
    /// rolled-back state of their own. Only the round overlay is event driven (rounds only end on confirmed frames).
    /// </summary>
    public class EHGameHUD : EHBaseHUD
    {
        private const int FramesPerSecond = 60;
        public EHPlayerUI[] PlayerUIList;
        public TMP_Text TimerText;
        
        [SerializeField] private EHUIOverlay UIOverlay;
        [SerializeField] private EHCinematicUI CinematicUI;

        private int ShownSecondsRemaining = int.MinValue;

        public override void InitializeGameHUD(EHMatchConfig gameConfig)
        {
            base.InitializeGameHUD(gameConfig);
            for (int i = 0; i < gameConfig.PlayerConfigs.Length; i++)
            {
                if (PlayerUIList.Length > i)
                {
                    PlayerUIList[i].SetupCharacterUI(EHGameInstance.Instance.GameState.GetPlayerControllerByIndex(i).PossessedCharacter);
                }
            }

            UIOverlay.transform.SetParent(null);
            UIOverlay.InitializeGameConfig(gameConfig);
            EHGameState.EMatchState CurrentState = EHGameInstance.Instance.GameState.r_MatchState;
            OnMatchStateChanged(CurrentState, CurrentState);
            EHGameInstance.Instance.GameState.OnCurrentGameStateChanged += OnMatchStateChanged;
            RefreshFromGameState(false);
        }

        #region override methods
        public override void TickHUD()
        {
            base.TickHUD();
            // Replayed frames are skipped: the last real frame (or the rollback itself) redraws from the final state
            if (!EHLocalGameMode.IsResimulatingFrame)
            {
                RefreshFromGameState(true);
            }
        }
        #endregion override methods

        /// <summary>
        /// Redraws the HUD from the current game state. Call after a rollback; TickHUD calls it every real frame.
        /// </summary>
        /// <param name="AdvanceAnimations">True once per real frame, for the effects that move on their own (health drain)</param>
        public void RefreshFromGameState(bool AdvanceAnimations)
        {
            EHGameState GameState = EHGameInstance.Instance.GameState;
            if (!GameState) return;
            int CurrentTick = GameState.r_SimulationTick;
            foreach (EHPlayerUI PlayerUI in PlayerUIList)
            {
                if (PlayerUI) PlayerUI.RefreshFromGameState(CurrentTick, AdvanceAnimations);
            }
            UpdateTimerText(GameState);
            if (CinematicUI) CinematicUI.RefreshFromGameState(CurrentTick);
        }

        private void UpdateTimerText(EHGameState GameState)
        {
            int TicksRemaining = GameState.TicksRemaining;
            int SecondsRemaining = (TicksRemaining + FramesPerSecond - 1) / FramesPerSecond; //This equation is used to ceil our int value
            if (SecondsRemaining == ShownSecondsRemaining) return;
            ShownSecondsRemaining = SecondsRemaining;
            TimerText.text = (SecondsRemaining < ushort.MaxValue / 60) ? SecondsRemaining.ToString("00") : "∞";
        }

        private void OnMatchStateChanged(EHGameState.EMatchState MatchState, EHGameState.EMatchState OldState)
        {
            UIOverlay.OnMatchStateChanged(MatchState);
        }

        /// <summary>
        /// Moves the round overlay's animation one game frame, for stepping a paused replay
        /// </summary>
        public void StepOverlayOneFrame() => UIOverlay.StepOneFrame();

        public EHCinematicUI GetCinematicUI() => CinematicUI;
    }
}
