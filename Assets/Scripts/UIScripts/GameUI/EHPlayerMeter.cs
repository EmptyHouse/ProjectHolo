using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.PlayerState;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EmptyHouseGames.ProjectHolo.UI.Game
{
    /// <summary>
    /// Super meter display. A view of EHPlayerState.r_TotalMeter, refreshed by the HUD, so it has no saved state.
    /// </summary>
    public class EHPlayerMeter : MonoBehaviour
    {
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

        private EHPlayerState PlayerState;
        private float ShownMeter = float.NaN;

        public void InitializeBindCharacter(EHPlayableCharacter PlayableCharacter)
        {
            PlayerState = PlayableCharacter.CharacterController.PlayerState;
            RefreshFromGameState();
        }

        public void RefreshFromGameState()
        {
            if (!PlayerState) return;
            float TotalMeter = PlayerState.r_TotalMeter;
            if (TotalMeter == ShownMeter) return;
            ShownMeter = TotalMeter;
            SetMeterProgress(TotalMeter);
        }

        private void SetMeterLevel(int MeterLevel)
        {
            int AdjustedMeterLevel = Mathf.Clamp(MeterLevel, 0, MeterColors.Length - 1);
            MeterText.text = MeterLevel.ToString();
            MeterFrontImage.color = MeterColors[AdjustedMeterLevel];
        }

        private void SetMeterProgress(float TotalMeter)
        {
            SetMeterLevel(EHPlayerState.MeterToBars(TotalMeter));
            float RemainingMeter = TotalMeter;
            MeterFrontImage.fillAmount = RemainingMeter / (EHPlayerState.MaxMeterBars * EHPlayerState.MeterIncrements);
        }
    }
}
