using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.UI.Game;
using TMPro;
using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.UI.HUD
{
    public class EHGameHUD : EHBaseHUD
    {
        private const int FramesPerSecond = 60;
        public EHPlayerUI[] PlayerUIList;
        public TMP_Text TimerText;
        
        [SerializeField] private EHUIOverlay UIOverlay;
        [SerializeField] private EHCinematicUI CinematicUI;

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
        }

        #region override methods
        public override void TickHUD()
        {
            base.TickHUD();
            UpdateTimerText();
        }
        #endregion override methods

        private void UpdateTimerText()
        {
            int TicksRemaining = EHGameInstance.Instance.GameState.TicksRemaining;
            int SecondsRemaining = (TicksRemaining + FramesPerSecond - 1) / FramesPerSecond; //This equation is used to ceil our int value
            TimerText.text = (SecondsRemaining < ushort.MaxValue / 60) ? SecondsRemaining.ToString("00") : "∞";
        }

        private void OnMatchStateChanged(EHGameState.EMatchState MatchState, EHGameState.EMatchState OldState)
        {
            UIOverlay.OnMatchStateChanged(MatchState);
        }

        public EHCinematicUI GetCinematicUI() => CinematicUI;
    }
}

