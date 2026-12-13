using System.Collections;
using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.UI.Training
{
    public class EHTrailingLine : MonoBehaviour
    {
        private RectTransform CachedRect;
        private EHTrainingJoystickUI JoystickUI;

        private void Awake()
        {
            CachedRect = GetComponent<RectTransform>();
        }

        public void StartTrailingLine(EHTrainingJoystickUI JoystickUI, FVector2 Origin, FVector2 End)
        {
            if (!gameObject.activeInHierarchy) return;
        
            this.JoystickUI = JoystickUI;
            CachedRect.pivot = new Vector2(.5f, 0);
            CachedRect.anchoredPosition = Origin;
            CachedRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Vector2.Distance(Origin, End) + .5f);
            FVector2 Offset = End - Origin;
            CachedRect.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(-Offset.X, Offset.Y) * Mathf.Rad2Deg);
            StartCoroutine(DeleteLineAfterTime());
        }

        private IEnumerator DeleteLineAfterTime()
        {
            yield return new WaitForSeconds(.016f * 20);
            JoystickUI.OnTrailingLineComplete(this);
        }
    }
}
