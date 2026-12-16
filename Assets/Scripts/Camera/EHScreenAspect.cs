using System;
using UnityEngine;
using UnityEngine.UI;

namespace EmptyHouseGames.ProjectHolo.Camera
{
    /// <summary>
    /// Keeps the game looking 16:9 on every screen shape by drawing black bars over everything outside a centred 16:9
    /// area. Cameras still render the full screen: post processing does not support a Camera.rect viewport on mobile.
    /// Creates itself when the game starts and lives for the whole run, so no scene has to set it up.
    /// Display only. Nothing simulated or saved may read from here, because screens differ between online players
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class EHScreenAspect : MonoBehaviour
    {
        private const float TargetAspect = 16f / 9f;
        // Above the game UI (0) and below the mobile controls (10), which are allowed to sit on the bars
        private const int BarSortingOrder = 5;

        /// <summary>
        /// Raised after the screen changes size, once the bars and FitOrthographicSize use the new shape
        /// </summary>
        public static event Action OnScreenSizeChanged;

        // How much taller than normal the view has to be for the full 16:9 width to fit. 1 unless narrower than 16:9
        private static float NarrowScreenScale = 1f;

        private RectTransform FirstBar;
        private RectTransform SecondBar;
        private Vector2Int ScreenSize;

        /// <summary>
        /// The orthographic size that shows at least the full 16:9 view on this screen. An orthographic size fixes the
        /// height, so a narrower screen would otherwise cut off the sides
        /// </summary>
        public static float FitOrthographicSize(float OrthographicSize) => OrthographicSize * NarrowScreenScale;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void CreateInstance()
        {
            GameObject AspectObject = new GameObject("ScreenAspect", typeof(Canvas), typeof(EHScreenAspect));
            DontDestroyOnLoad(AspectObject);
        }

        private void Awake()
        {
            Canvas BarCanvas = GetComponent<Canvas>();
            BarCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            BarCanvas.sortingOrder = BarSortingOrder;
            FirstBar = CreateBar("LeftOrBottomBar");
            SecondBar = CreateBar("RightOrTopBar");
            RefreshIfScreenChanged();
        }

        private void Update()
        {
            RefreshIfScreenChanged();
        }

        private RectTransform CreateBar(string BarName)
        {
            GameObject BarObject = new GameObject(BarName, typeof(RectTransform), typeof(Image));
            BarObject.transform.SetParent(transform, false);
            Image BarImage = BarObject.GetComponent<Image>();
            BarImage.color = Color.black;
            BarImage.raycastTarget = false;
            return (RectTransform)BarObject.transform;
        }

        private void RefreshIfScreenChanged()
        {
            Vector2Int NewSize = new Vector2Int(Screen.width, Screen.height);
            // A minimised window can report no size
            if (NewSize == ScreenSize || NewSize.x <= 0 || NewSize.y <= 0)
            {
                return;
            }
            ScreenSize = NewSize;

            float WidthRelativeToTarget = (float)NewSize.x / NewSize.y / TargetAspect;
            NarrowScreenScale = Mathf.Max(1f, 1f / WidthRelativeToTarget);
            if (WidthRelativeToTarget >= 1f)
            {
                float BarWidth = (1f - 1f / WidthRelativeToTarget) * 0.5f;
                SetBar(FirstBar, Vector2.zero, new Vector2(BarWidth, 1f));
                SetBar(SecondBar, new Vector2(1f - BarWidth, 0f), Vector2.one);
            }
            else
            {
                float BarHeight = (1f - WidthRelativeToTarget) * 0.5f;
                SetBar(FirstBar, Vector2.zero, new Vector2(1f, BarHeight));
                SetBar(SecondBar, new Vector2(0f, 1f - BarHeight), Vector2.one);
            }
            OnScreenSizeChanged?.Invoke();
        }

        private static void SetBar(RectTransform Bar, Vector2 AnchorMin, Vector2 AnchorMax)
        {
            Bar.anchorMin = AnchorMin;
            Bar.anchorMax = AnchorMax;
            Bar.offsetMin = Vector2.zero;
            Bar.offsetMax = Vector2.zero;
        }
    }
}
