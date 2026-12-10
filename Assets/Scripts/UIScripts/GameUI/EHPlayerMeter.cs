using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.PlayerState;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EmptyHouseGames.ProjectHolo.UI.Game
{
    public class EHPlayerMeter : MonoBehaviour, ISerializable, IRollbackTestIgnored
    {
        /// <summary>
        /// Rollback id, set by EHGameSerializationManager when this is registered (its index in the registration list).
        /// Saved state refers to this object by this id. -1 while not registered.
        /// </summary>
        public int SimId { get; set; } = -1;

        private class PlayerMeterStateHolder : EHStateHolder
        {
            public float TotalMeter;
        }
        [SerializeField]
        private Color[] MeterColors;
        [SerializeField] 
        private Image MeterFrontImage;
        [SerializeField] 
        private Image MeterBackImage;
        [SerializeField]
        private TMP_Text MeterText;
        [SerializeField]
        private int TestMeterProgress;

        #region replicated values
        private PlayerMeterStateHolder playerMeterStateHolder;

        private float r_TotalMeter
        {
            get => playerMeterStateHolder.TotalMeter;
            set => playerMeterStateHolder.TotalMeter = value;
        }
        #endregion
        #region monobehaviour methods

        private void Awake()
        {
            playerMeterStateHolder = new PlayerMeterStateHolder();
        }
        #endregion monobehaviour methods

        public void InitializeBindCharacter(EHPlayableCharacter PlayableCharacter)
        {
            PlayableCharacter.CharacterController.PlayerState.OnMeterUpdated += SetMeterProgress;
            SetMeterProgress(PlayableCharacter.CharacterController.PlayerState.r_TotalMeter);
        }

        private void SetMeterLevel(int MeterLevel)
        {
            int AdjustedMeterLevel = Mathf.Clamp(MeterLevel, 0, MeterColors.Length - 1);
            MeterText.text = MeterLevel.ToString();
            MeterFrontImage.color = MeterColors[AdjustedMeterLevel];
        }

        private void SetMeterProgress(float TotalMeter)
        {
            r_TotalMeter = TotalMeter;
            SetMeterLevel(EHPlayerState.MeterToBars(TotalMeter));
            float RemainingMeter = TotalMeter;
            MeterFrontImage.fillAmount = RemainingMeter / (EHPlayerState.MaxMeterBars * EHPlayerState.MeterIncrements);
        }

        public EHStateHolder SaveStateHolder()
        {
            return playerMeterStateHolder;
        }

        public void LoadStateHolder(EHStateHolder ReloadState)
        {
            playerMeterStateHolder = ReloadState as PlayerMeterStateHolder;
            SetMeterProgress(playerMeterStateHolder.TotalMeter);
        }
    }
}