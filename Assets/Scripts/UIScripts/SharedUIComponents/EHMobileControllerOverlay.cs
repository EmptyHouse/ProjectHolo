using UnityEngine;
using UnityEngine.UI;

public class EHMobileControllerOverlay : MonoBehaviour
{
    private void Awake()
    {
        if (Application.platform != RuntimePlatform.Android && !Application.isEditor)
        {
            Destroy(this.gameObject);
            return;
        }
        float Scale = 16f / 9f;
        float ScreenRatio = (float)Screen.width / Screen.height;
        if (ScreenRatio > Scale)
        {
            GetComponent<CanvasScaler>().matchWidthOrHeight = 1;
        }

        DontDestroyOnLoad(this.gameObject);
    }
}
