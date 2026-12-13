using System.Collections;
using EmptyHouseGames.ProjectHolo.Managers;
using UnityEngine;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.UI;

namespace EmptyHouseGames.ProjectHolo.UI.Shared
{
    public class EHMobileControllerOverlay : MonoBehaviour
    {
        [SerializeField] private bool ShowInEditor = false;
        [SerializeField] private Vector2 JoystickOffset;
        [SerializeField] private Image OnScreenJoystick;
        [SerializeField] private Image HideIcon;
        [SerializeField] private CanvasGroup Container;
        private Canvas CanvasComponent;
        private bool IsHidingOverlay;
    
        private void Awake()
        {
            if (Application.platform != RuntimePlatform.Android && !(Application.isEditor && ShowInEditor))
            {
                Destroy(gameObject);
                return;
            }

            CanvasComponent = GetComponent<Canvas>();
            float Scale = 16f / 9f;
            float ScreenRatio = (float)Screen.width / Screen.height;
            if (ScreenRatio > Scale)
            {
                GetComponent<CanvasScaler>().matchWidthOrHeight = 1;
            }
            DontDestroyOnLoad(this.gameObject);
        }

        private void Start()
        {
            StartCoroutine(WaitOneFrameBeforeSet());
            EHGameInstance.Instance.OnWorldInitializedEvent += OnWorldInitializedEvent;
        }

        private void OnWorldInitializedEvent()
        {
            StartCoroutine(WaitOneFrameSortingOrder());
        }

        private IEnumerator WaitOneFrameSortingOrder()
        {
            yield return null;
            CanvasComponent.sortingOrder = 10;
        }

        private IEnumerator WaitOneFrameBeforeSet()
        {
            yield return null;
            Vector2 OffsetValues = new Vector2(Screen.width / CanvasComponent.scaleFactor, Screen.height / CanvasComponent.scaleFactor);
            OffsetValues /= 2f;
            Vector2 JoystickSize = new Vector2(OnScreenJoystick.rectTransform.rect.width,
                OnScreenJoystick.rectTransform.rect.height) / 2f;
            OffsetValues *= -1;
            OffsetValues += JoystickOffset + JoystickSize;
            OnScreenJoystick.rectTransform.anchoredPosition = OffsetValues;
            yield return null;
            OnScreenJoystick.GetComponent<OnScreenStick>().enabled = true;
        }

        public void OnHideOverlay()
        {
            HideIcon.gameObject.SetActive(IsHidingOverlay);
            IsHidingOverlay = !IsHidingOverlay;
            Container.alpha = !IsHidingOverlay ? 0.6f : 0;
            Image[] Inputs = Container.GetComponentsInChildren<Image>();
            foreach (var Input in Inputs)
            {
                Input.raycastTarget = !IsHidingOverlay;
            }
        }
    }
}