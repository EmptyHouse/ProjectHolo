using System.Collections;
using EmptyHouseGames.ProjectHolo.Managers;
using UnityEngine;
using UnityEngine.UI;

namespace EmptyHouseGames.ProjectHolo.UI.Shared
{
    public class EHMobileControllerOverlay : MonoBehaviour
    {
        [SerializeField] private bool ShowInEditor = false;
        [Tooltip("Parent of all the controls. Kept inside the screen's safe area")]
        [SerializeField] private RectTransform SafeAreaRoot;
        [SerializeField] private Image HideIcon;
        [SerializeField] private CanvasGroup Container;
        private Canvas CanvasComponent;
        private bool IsHidingOverlay;
        private Rect AppliedSafeArea;
        private Vector2 AppliedScreenSize;
    
        private void Awake()
        {
            if (Application.platform != RuntimePlatform.Android && !(Application.isEditor && ShowInEditor))
            {
                Destroy(gameObject);
                return;
            }

            CanvasComponent = GetComponent<Canvas>();
            FitToSafeArea();
            DontDestroyOnLoad(this.gameObject);
        }

        private void Start()
        {
            EHGameInstance.Instance.OnWorldInitializedEvent += OnWorldInitializedEvent;
        }

        private void Update()
        {
            FitToSafeArea();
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

        /// <summary>
        /// The controls use the whole screen, black bars included, but stay clear of notches and rounded corners.
        /// They are anchored to the edges of this area, so on wide screens they sit on the side bars as far as they fit
        /// </summary>
        private void FitToSafeArea()
        {
            Rect SafeArea = Screen.safeArea;
            Vector2 ScreenSize = new Vector2(Screen.width, Screen.height);
            if (SafeArea == AppliedSafeArea && ScreenSize == AppliedScreenSize || ScreenSize.x <= 0 || ScreenSize.y <= 0)
            {
                return;
            }
            AppliedSafeArea = SafeArea;
            AppliedScreenSize = ScreenSize;
            SafeAreaRoot.anchorMin = SafeArea.min / ScreenSize;
            SafeAreaRoot.anchorMax = SafeArea.max / ScreenSize;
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