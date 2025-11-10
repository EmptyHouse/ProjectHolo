using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.PlayerState;
using TMPro;

using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.UI.Game
{
    public class EHComboCounter : MonoBehaviour
    {
        private readonly int Anim_HitComboAnimation = Animator.StringToHash("OnHitAnimation");
        private Animator Anim;
        [SerializeField]
        private TMP_Text ComboCountText;
        [SerializeField] 
        private TMP_Text DamageText;
        [SerializeField] private Color ComboBreakColor;

        private Color DefaultColor;
        private int PreviousCount;
        #region monobehaviour methods

        private void Awake()
        {
            Anim = GetComponent<Animator>();
            DefaultColor = ComboCountText.color;
        }
        #endregion monobehaviour methods
    
        public void InitializeBindToCharacter(EHPlayableCharacter Character)
        {
            Character.CharacterController.PlayerState.OnComboCountUpdated += OnComboCountUpdated;
            Character.CharacterController.PlayerState.OnComboBreakStarted += OnComboBreakStarted;
        }

        private void OnComboCountUpdated(FComboData ComboData)
        {
            if (ComboData.ComboCount <= 1)
            {
                PreviousCount = 0;
                return;
            }
            if (PreviousCount == 0) ComboCountText.color = DefaultColor;

            ComboCountText.text = ComboData.ComboCount.ToString();
            DamageText.text = ComboData.ComboDamage.ToString();
            Anim.Play(Anim_HitComboAnimation, -1, 0f);
            PreviousCount = ComboData.ComboCount;
        }

        private void OnComboBreakStarted()
        {
            ComboCountText.color = ComboBreakColor;
        }
    }

}
