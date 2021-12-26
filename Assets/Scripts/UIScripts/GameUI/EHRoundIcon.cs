using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EmptyHouseGames.ProjectHolo.UI
{
    public class EHRoundIcon : MonoBehaviour
    {
        private bool CachedPlayerWonRoun;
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
        #endregion monobehaviour methods
        public void SetRoundIconOn(bool PlayerWonRound)
        {
            this.CachedPlayerWonRoun = PlayerWonRound;
        }

        private void UpdateRoundIconDisplay()
        {
            RoundImage.sprite = CachedPlayerWonRoun ? WinIcon : LoseIcon;
        }
    }
}

