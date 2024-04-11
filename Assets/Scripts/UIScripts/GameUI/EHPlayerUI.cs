
using TMPro;
using UnityEngine;
using UnityEngine.UI;


namespace EmptyHouseGames.ProjectHolo.UI
{
    public class EHPlayerUI : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField]
        private Image CharacterPortrait;
        [SerializeField]
        private EHLocalizedTextComponent CharacterName;
        [SerializeField] 
        private TMP_Text CharacterNameTextComponent;
        [SerializeField]
        private EHHealthBar HealthBarDisplay;
        [SerializeField] 
        private bool IsFlipped;
        [SerializeField] 
        private EHRoundIconContainer RoundIconContainer;
        [SerializeField] 
        private EHComboCounter ComboCounter;
        [SerializeField] 
        private EHGameEventNotice EventNotice;
        [SerializeField] 
        private EHPlayerMeter PlayerMeter;

        [SerializeField] private EHCounterNotifyUI CounterNotifyUI;

        private string CachedCharacterId;
        private RectTransform rectTransform;
        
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
            HealthBarDisplay.InitializeHealthBar(PlayableCharacter);
            PlayableCharacter.AttackComponent.OnCharacterLandedCounter += OnCharacterLandedCounter;
            PlayableCharacter.CharacterController.PlayerState.OnRoundWonEvent += OnRoundWinsUpdated;
            ComboCounter.InitializeBindToCharacter(PlayableCharacter);
            EventNotice.InitializeBindCharacter(PlayableCharacter);
            PlayerMeter.InitializeBindCharacter(PlayableCharacter);
        }

        private void OnRoundWinsUpdated(int RoundsWon)
        {
            RoundIconContainer.SetRoundsWon(RoundsWon);
        }

        private void OnCharacterLandedCounter()
        {
            CounterNotifyUI.PlayNotifyAnimation();
        }
    }
}

