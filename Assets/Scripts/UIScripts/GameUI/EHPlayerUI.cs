using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.DataTables;
using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.PlayerState;
using EmptyHouseGames.ProjectHolo.UI.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;


namespace EmptyHouseGames.ProjectHolo.UI
{
    /// <summary>
    /// One player's HUD. Everything on it is a view of the game state, redrawn by EHGameHUD.RefreshFromGameState.
    /// </summary>
    public class EHPlayerUI : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private Image CharacterPortrait;
        [SerializeField] private EHLocalizedTextComponent CharacterName;
        [SerializeField] private TMP_Text CharacterNameTextComponent;
        [SerializeField] private EHHealthBar HealthBarDisplay;
        [SerializeField] private bool IsFlipped;
        [SerializeField] private EHRoundIconContainer RoundIconContainer;
        [SerializeField] private EHComboCounter ComboCounter;
        [SerializeField] private EHGameEventNotice EventNotice;
        [SerializeField] private EHPlayerMeter PlayerMeter;

        private string CachedCharacterId;
        private RectTransform rectTransform;
        private EHPlayerState PlayerState;
        private int ShownRoundsWon = -1;
        
        #region monobehaviour methods

        private void Awake()
        {
            rectTransform = GetComponent<RectTransform>();
        }

        private void OnValidate()
        {
            if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
            Vector3 LocalScale = IsFlipped ? new Vector3(-1, 1, 1) : Vector3.one;
            rectTransform.localScale = LocalScale;
            CharacterNameTextComponent.rectTransform.localScale = LocalScale;
            CharacterNameTextComponent.alignment = IsFlipped ? TextAlignmentOptions.BottomRight : TextAlignmentOptions.BottomLeft;

        }
        #endregion monobehaviour methods

        public void SetupCharacterUI(EHPlayableCharacter PlayableCharacter)
        {
            if (PlayableCharacter == null)
            {
                Debug.LogError("Playable Character Was Null...");
                return;
            }
            this.CachedCharacterId = PlayableCharacter.GetCharacterId();
            EHCharacterData CharacterData = EHGameInstance.Instance.DataTableManager.GetCharacterDataById(this.CachedCharacterId);
            if (CharacterData == null)
            {
                Debug.LogWarning("Invalid Character Data. Not Found: " + this.CachedCharacterId);
                return;
            }
            CharacterPortrait.sprite = CharacterData.CharacterIcon;
            CharacterName.SetText(CharacterData.CharacterName);
            PlayerState = PlayableCharacter.CharacterController.PlayerState;
            HealthBarDisplay.InitializeHealthBar(PlayableCharacter);
            ComboCounter.InitializeBindToCharacter(PlayableCharacter);
            EventNotice.InitializeBindCharacter(PlayableCharacter);
            PlayerMeter.InitializeBindCharacter(PlayableCharacter);
        }

        /// <summary>
        /// Redraws this player's HUD from the game state
        /// </summary>
        /// <param name="CurrentTick">GameState.r_SimulationTick</param>
        /// <param name="AdvanceAnimations">True once per real frame, for the effects that move on their own (health drain)</param>
        public void RefreshFromGameState(int CurrentTick, bool AdvanceAnimations)
        {
            if (!PlayerState) return;
            HealthBarDisplay.RefreshFromGameState(AdvanceAnimations);
            PlayerMeter.RefreshFromGameState();
            ComboCounter.RefreshFromGameState(CurrentTick);
            EventNotice.RefreshFromGameState(CurrentTick);
            int RoundsWon = PlayerState.r_RoundsWon;
            if (RoundsWon != ShownRoundsWon)
            {
                ShownRoundsWon = RoundsWon;
                RoundIconContainer.SetRoundsWon(RoundsWon);
            }
        }
    }
}
