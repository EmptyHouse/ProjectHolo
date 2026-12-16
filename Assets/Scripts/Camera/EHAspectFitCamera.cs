using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.Camera
{
    /// <summary>
    /// For an orthographic camera nothing else zooms, such as the character select ones: zooms it out on screens
    /// narrower than 16:9 so the full 16:9 view still fits. The match camera does this itself, see EHFollowCamera
    /// </summary>
    [RequireComponent(typeof(UnityEngine.Camera))]
    public class EHAspectFitCamera : MonoBehaviour
    {
        private UnityEngine.Camera AssociatedCamera;
        private float DefaultOrthographicSize;

        private void Awake()
        {
            AssociatedCamera = GetComponent<UnityEngine.Camera>();
            DefaultOrthographicSize = AssociatedCamera.orthographicSize;
            EHScreenAspect.OnScreenSizeChanged += FitCamera;
            FitCamera();
        }

        private void OnDestroy()
        {
            EHScreenAspect.OnScreenSizeChanged -= FitCamera;
        }

        private void FitCamera()
        {
            AssociatedCamera.orthographicSize = EHScreenAspect.FitOrthographicSize(DefaultOrthographicSize);
        }
    }
}
