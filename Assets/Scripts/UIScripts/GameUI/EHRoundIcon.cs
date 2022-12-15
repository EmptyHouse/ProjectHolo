using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EmptyHouseGames.ProjectHolo.UI
{
    public class EHRoundIcon : MonoBehaviour
    {
        [SerializeField]
        private bool CachedPlayerWonRound;
        [SerializeField]
        private Sprite WinIcon;
        [SerializeField]
        private Sprite LoseIcon;
        private Image RoundImage;

        #region monobehaviour methods
        private void Awake()
        {
            RoundImage = GetComponent<Image>();
        }
        
        private void OnValidate()
        {
            if (!Application.isPlaying)
            {
                if (!RoundImage)
                {
                    RoundImage = GetComponent<Image>();
                }
                UpdateRoundIconDisplay();
            }
        }
        #endregion monobehaviour methods
        public void SetRoundIconWon(bool PlayerWonRound)
        {
            this.CachedPlayerWonRound = PlayerWonRound;
            UpdateRoundIconDisplay();
        }

        private void UpdateRoundIconDisplay()
        {
            if (!RoundImage) return;
            RoundImage.sprite = CachedPlayerWonRound ? WinIcon : LoseIcon;
        }
    }
}

