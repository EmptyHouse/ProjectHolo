using System.Collections;
using UnityEngine;
using UnityEngine.UI;

using EmptyHouseGames.ProjectHolo.UI.HUD;


namespace EmptyHouseGames.ProjectHolo.UI.Shared
{
    public class EHThrobberPopup : EHBaseScene
    {
        [SerializeField]
        private Text PopupTitle;
        [SerializeField]
        private Image ThrobberImage;


        [Header("Animation Values")]
        [SerializeField]
        private float ThrobberRotationTime = 2f;

        #region monobehaivour methods
        private void OnEnable()
        {
            StartCoroutine(AnimateThrobber());
        }
        #endregion monobehaviour methods

        public void SetPopupTitleText(string UpdatedText)
        {
            PopupTitle.text = UpdatedText;
        }

        public IEnumerator AnimateThrobber()
        {
            float DegreesPerSecond = 360f / ThrobberRotationTime;
            float TotalRotation = 0;
            while (gameObject.activeSelf)
            {
                yield return null;
                TotalRotation += Time.deltaTime * DegreesPerSecond;
                if (TotalRotation > 360f)
                {
                    TotalRotation -= 360f;
                }
                ThrobberImage.rectTransform.localRotation = Quaternion.Euler(0, 0, -TotalRotation);
            }
        }
    }
}

