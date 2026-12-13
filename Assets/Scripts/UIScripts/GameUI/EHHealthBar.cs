using EmptyHouseGames.ProjectHolo.CharacterComponent;
using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.Controllers;
using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.PlayerState;
using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.UI.Game
{
    /// <summary>
    /// Health and burst display. It is a view of the game state, refreshed by the HUD after each real frame (and after
    /// a rollback), so it has no saved state of its own.
    /// </summary>
    public class EHHealthBar : MonoBehaviour
    {
        [Tooltip("The display for our character actual remaining health")]
        [SerializeField] private EHSlider TopSliderBar;
        [Tooltip("The display for our character's potential remaining health")]
        [SerializeField] private EHSlider BottomSlider;
    
        [Header("Burst Values")]
        [Tooltip("Display to show when our burst mechanic is available")]
        [SerializeField] private EHSlider BurstSlider;
        [SerializeField] private Sprite MaxBurstSprite;
        [SerializeField] private Sprite ChargingBurstSprite;
        [SerializeField] private float HealthDecrementRate = 1000f;

        private EHDamageableComponent CachedCharacterDamageComponent;
        private EHPlayerState PlayerState;
        private EHPlayerState OpponentPlayerState;
        private bool? ShownBurstFull;

        public void InitializeHealthBar(EHPlayableCharacter Character)
        {
            if (Character == null)
            {
                Debug.LogWarning("Character was null.....");
                return;
            }
            EHDamageableComponent CharacterDamageableComponent = Character.GetComponent<EHDamageableComponent>();
            if (CharacterDamageableComponent == null)
            {
                Debug.LogWarning("Character '" + Character.name + "' did not have a Damageable Component attached. Cannot track health in UI component");
                return;
            }
            CachedCharacterDamageComponent = CharacterDamageableComponent;
            TopSliderBar.SetMaxValue(CharacterDamageableComponent.GetMaxHealth());
            TopSliderBar.SetValue(CharacterDamageableComponent.r_Health);
            BottomSlider.SetMaxValue(CharacterDamageableComponent.GetMaxHealth());
            BottomSlider.SetValue(CharacterDamageableComponent.r_Health);

            PlayerState = Character.CharacterController.PlayerState;
            BurstSlider.SetMaxValue((int)EHPlayerState.MaxBurst);
            EHBaseController OpponentController = EHGameInstance.Instance.GameState.GetOpponentController(PlayerState.OwningController);
            OpponentPlayerState = OpponentController ? OpponentController.PlayerState : null;
            RefreshFromGameState(false);
        }

        /// <summary>
        /// Shows the current game state.
        /// </summary>
        /// <param name="AdvanceDrain">True once per real frame: moves the damage bar toward the current health</param>
        public void RefreshFromGameState(bool AdvanceDrain)
        {
            if (!CachedCharacterDamageComponent || !PlayerState) return;

            int Health = CachedCharacterDamageComponent.r_Health;
            TopSliderBar.SetValueIfChanged(Health);

            // The bottom bar keeps the health from before the opponent's current combo and drains once the combo ends.
            // It is only a visual effect, so it isn't saved: after a rollback it settles to the corrected health.
            int Bottom = BottomSlider.GetValue();
            if (Bottom < Health)
            {
                Bottom = Health; // health went up (training reset), or a rollback undid a hit
            }
            else if (AdvanceDrain && Bottom > Health && (!OpponentPlayerState || OpponentPlayerState.r_ComboData.ComboCount <= 0))
            {
                Bottom = (int)Mathf.MoveTowards(Bottom, Health, HealthDecrementRate);
            }
            BottomSlider.SetValueIfChanged(Bottom);

            float Burst = PlayerState.r_TotalBurst;
            BurstSlider.SetValueIfChanged((int)Burst);
            bool BurstFull = Burst >= EHPlayerState.MaxBurst;
            if (ShownBurstFull != BurstFull)
            {
                ShownBurstFull = BurstFull;
                BurstSlider.SetFillImage(BurstFull ? MaxBurstSprite : ChargingBurstSprite);
            }
        }
    }
}
