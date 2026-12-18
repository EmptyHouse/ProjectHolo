using EmptyHouseGames.ProjectHolo.Library;
using EmptyHouseGames.ProjectHolo.Managers;

using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EmptyHouseGames.ProjectHolo.UI.Game
{
    public class EHUIOverlay : MonoBehaviour
    {
        [Header("UI Members")] 
        [SerializeField] private TMP_Text RoundCountText;
        [SerializeField] private EHFadeInUI FadeUI;

        [SerializeField] private RectTransform BorderMask; 
    
    
        private readonly int Anim_MatchStart = Animator.StringToHash("GameIntro_Overlay");
        private readonly int Anim_RoundStart = Animator.StringToHash("RoundStart_Overlay");
        private readonly int Anim_RoundEnd = Animator.StringToHash("RoundEnd_Overlay");
        private readonly int Anim_RoundEndTransition = Animator.StringToHash("RoundTransition_Overlay");
        private readonly int Anim_EndMatch = Animator.StringToHash("EndMatch_Overlay");
    
        [SerializeField] private Animator anim;
        [SerializeField] private EHMatchIntroCharFrame[] CharFrames;
        [SerializeField] private EHLocalizedTextComponent WinnerText;
        [SerializeField] private Image UnderlayImage;

        private FText winnerText = "Gam_Win";
        private FText drawText = "Gam_Draw";

        private void Awake()
        {
            float Scale = 16f / 9f;
            float ScreenRatio = (float)Screen.width / Screen.height;
            if (ScreenRatio > Scale)
            {
                GetComponent<CanvasScaler>().matchWidthOrHeight = 1;
            }
        }

        public void SetUnderlayImageVisible(bool Visible)
        {
            UnderlayImage?.gameObject.SetActive(Visible);
        }

        public void InitializeGameConfig(EHMatchConfig Config)
        {
            int i = 0;
            foreach (var PlayerConfig in Config.PlayerConfigs)
            {
                CharFrames[i].SetCharacterData(PlayerConfig.CharacterId);
                ++i;
            }
        }

        public void OnMatchStateChanged(EHGameState.EMatchState MatchState)
        {
            switch (MatchState)
            {
                case EHGameState.EMatchState.Intro:
                    anim.Play(Anim_MatchStart);
                    return;
                case EHGameState.EMatchState.RoundStart:
                    RoundCountText.text = (EHGameInstance.Instance.GameState.r_CurrentMatchRound + 1).ToString();
                    anim.Play(Anim_RoundStart);
                    return;
                case EHGameState.EMatchState.EndRound:
                    anim.Play(Anim_RoundEnd);
                    return;
                case EHGameState.EMatchState.EndRoundTransition:
                    anim.Play(Anim_RoundEndTransition);
                    return;
                case EHGameState.EMatchState.EndMatch:
                    anim.Play(Anim_EndMatch);
                    SetWinnerText();
                    return;;
                case EHGameState.EMatchState.VictoryScreen:
                    // It would stick out from behind the end of match menu
                    WinnerText.GetComponent<TMP_Text>().enabled = false;
                    return;
                case EHGameState.EMatchState.EndMatchTransition:
                    FadeUI.FadeIn(1);
                    return;
            }
        }

        private void SetWinnerText()
        {
            int Winner = EHGameInstance.Instance.GameState.GetWinner();
            if (Winner < 0)
            {
                WinnerText.SetText(drawText);
            }
            else
            {
                WinnerText.SetTextWithParams(winnerText, $"P{Winner + 1}");
            }
        }

        public EHFadeInUI GetFadeInUI() => FadeUI;
    }
}