using EmptyHouseGames.ProjectHolo.Controllers;
using UnityEngine;
using UnityEngine.UI;

namespace EmptyHouseGames.ProjectHolo.UI.Training
{
    public class EHTrainingInput : MonoBehaviour
    {
        [SerializeField]
        private Color LightDown;
        [SerializeField]
        private Color LightUp;
        [SerializeField]
        private Color MediumDown;
        [SerializeField]
        private Color MediumUp;
        [SerializeField]
        private Color HeavyDown;
        [SerializeField]
        private Color HeavyUp;
        [SerializeField]
        private Color SpecialDown;
        [SerializeField]
        private Color SpecialUp;

        [SerializeField]
        private Sprite DirectionalSprite;
        [SerializeField]
        private Sprite DirectionalSpriteNeutral;
        [SerializeField]
        private Image DirectionalInput;
        [SerializeField]
        private Image LightInput;
        [SerializeField]
        private Image MediumInput;
        [SerializeField]
        private Image HeavyInput;
        [SerializeField]
        private Image SpecialInput;

        private RectTransform rectTransform;

        private void Awake()
        {
            rectTransform = (RectTransform) transform;
        }

        public void SetupFromInput(EHBaseController.EButtonInput ButtonInput)
        {
            LightInput.color = ((ButtonInput & EHBaseController.EButtonInput.Light) != 0) ? LightDown : LightUp;
            MediumInput.color = ((ButtonInput & EHBaseController.EButtonInput.Medium) != 0) ? MediumDown : MediumUp;
            HeavyInput.color = ((ButtonInput & EHBaseController.EButtonInput.Heavy) != 0) ? HeavyDown : HeavyUp;
            SpecialInput.color = ((ButtonInput & EHBaseController.EButtonInput.Special) != 0) ? SpecialDown : SpecialUp;
            int VerticalInput = 0;
            VerticalInput += ((ButtonInput & EHBaseController.EButtonInput.Up) != 0) ? 1 : 0;
            VerticalInput += ((ButtonInput & EHBaseController.EButtonInput.Down) != 0) ? -1 : 0;
            int HorizontalInput = 0;
            HorizontalInput += ((ButtonInput & EHBaseController.EButtonInput.Right) != 0) ? 1 : 0;
            HorizontalInput += ((ButtonInput & EHBaseController.EButtonInput.Left) != 0) ? -1 : 0;
            if (HorizontalInput == 0 && VerticalInput == 0)
            {
                DirectionalInput.sprite = DirectionalSpriteNeutral;
                DirectionalInput.rectTransform.rotation = Quaternion.identity;
            }
            else
            {
                DirectionalInput.sprite = DirectionalSprite;
                float Rotation = Mathf.Atan2(-HorizontalInput, VerticalInput);
                DirectionalInput.rectTransform.rotation = Quaternion.Euler(0, 0, Rotation * Mathf.Rad2Deg);
            }
        }

        public RectTransform GetRectTransform() => rectTransform;
    }

}