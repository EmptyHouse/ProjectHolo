using UnityEngine;
using UnityEngine.UI;

public class EHCharacterHUDOverlay : MonoBehaviour
{
    private void Awake()
    {
        float Scale = 16f / 9f;
        float ScreenRatio = (float)Screen.width / Screen.height;
        if (ScreenRatio > Scale)
        {
            GetComponent<CanvasScaler>().matchWidthOrHeight = 1;
        }
    }
}
