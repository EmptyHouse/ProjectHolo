using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.PlayerState;
using TMPro;

using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.UI.Game
{
    /// <summary>
    /// Combo counter. A view of the combo popup saved in EHPlayerState: the pop animation is set to the number of
    /// frames since the popup started, so after a rollback it shows exactly what the corrected game state says.
    /// </summary>
    public class EHComboCounter : MonoBehaviour
    {
        private const string HitComboClipName = "OnHitAnimation";
        private readonly int Anim_HitComboAnimation = Animator.StringToHash(HitComboClipName);
        private Animator Anim;
        [SerializeField]
        private TMP_Text ComboCountText;
        [SerializeField] 
        private TMP_Text DamageText;
        [SerializeField] private Color ComboBreakColor;

        private Color DefaultColor;
        private EHPlayerState PlayerState;
        private int AnimationFrames = 1;

        // What is on screen, so nothing is written again when it hasn't changed
        private int ShownPopupTick = -1;
        private int ShownFrame = -1;
        private int ShownCount = -1;
        private int ShownDamage = -1;
        private bool? ShownBroken;

        #region monobehaviour methods

        private void Awake()
        {
            Anim = GetComponent<Animator>();
            DefaultColor = ComboCountText.color;
        }
        #endregion monobehaviour methods
    
        public void InitializeBindToCharacter(EHPlayableCharacter Character)
        {
            PlayerState = Character.CharacterController.PlayerState;
            AnimationFrames = EHHUDAnimation.SetUpTickDriven(Anim, HitComboClipName);
        }

        /// <param name="CurrentTick">GameState.r_SimulationTick</param>
        public void RefreshFromGameState(int CurrentTick)
        {
            if (!PlayerState) return;

            int PopupTick = PlayerState.r_ComboPopupTick;
            if (PopupTick < 0 && ShownFrame < 0) return; // nothing has popped yet, leave the counter hidden

            FComboData Data = PlayerState.r_ComboPopupData;
            if (Data.ComboCount != ShownCount)
            {
                ShownCount = Data.ComboCount;
                ComboCountText.text = Data.ComboCount.ToString();
            }
            if (Data.ComboDamage != ShownDamage)
            {
                ShownDamage = Data.ComboDamage;
                DamageText.text = Data.ComboDamage.ToString();
            }
            bool Broken = PlayerState.r_ComboPopupBroken;
            if (ShownBroken != Broken)
            {
                ShownBroken = Broken;
                ComboCountText.color = Broken ? ComboBreakColor : DefaultColor;
            }

            // Past the end of the clip (or with no popup, after a rollback removed it) the counter rests faded out
            int Frame = PopupTick < 0 ? AnimationFrames : Mathf.Clamp(CurrentTick - PopupTick, 0, AnimationFrames);
            if (Frame == ShownFrame && PopupTick == ShownPopupTick) return;
            ShownFrame = Frame;
            ShownPopupTick = PopupTick;
            EHHUDAnimation.ShowFrame(Anim, Anim_HitComboAnimation, Frame, AnimationFrames);
        }
    }

    /// <summary>
    /// Helpers for HUD animations that are driven by game ticks instead of playing on their own, so they can be
    /// redrawn at any point after a rollback.
    /// </summary>
    public static class EHHUDAnimation
    {
        /// <summary>
        /// Stops the animator from advancing by itself and returns the length in game frames of the named clip.
        /// </summary>
        public static int SetUpTickDriven(Animator Anim, string ClipName)
        {
            if (!Anim) return 1;
            Anim.speed = 0;
            if (Anim.runtimeAnimatorController)
            {
                foreach (AnimationClip Clip in Anim.runtimeAnimatorController.animationClips)
                {
                    if (Clip && Clip.name == ClipName)
                    {
                        return Mathf.Max(1, Mathf.RoundToInt(Clip.length / EHTime.FixedDeltaTime));
                    }
                }
            }
            Debug.LogWarning($"Animation clip '{ClipName}' not found on {Anim.name}");
            return 60;
        }

        public static void ShowFrame(Animator Anim, int StateHash, int Frame, int TotalFrames)
        {
            if (!Anim || !Anim.isActiveAndEnabled) return;
            Anim.Play(StateHash, 0, (float)Frame / TotalFrames);
            Anim.Update(0);
        }
    }
}
