using UnityEngine.UI;
using UnityEngine;

public class EHFPSCounter : MonoBehaviour
{
    private const byte FrameAverageCount = 20;
    private byte CurrentFrameCount = 0;
    private float CachedDeltaTime = 0f;
    [SerializeField]
    private Text FPSCounterText;

    #region monobehaviour methods
    private void Start()
    {
        SetTextFromCachedDeltaTime(Time.unscaledDeltaTime * FrameAverageCount);
    }

    private void Update()
    {
        CachedDeltaTime += Time.unscaledDeltaTime;
        ++CurrentFrameCount;
        if (CurrentFrameCount >= FrameAverageCount)
        {
            CurrentFrameCount = 0;
            SetTextFromCachedDeltaTime(CachedDeltaTime);
            CachedDeltaTime = 0;
        }
    }
    #endregion monobehaviour methods

    private void SetTextFromCachedDeltaTime(float DeltaTime)
    {
        FPSCounterText.text = (1f / (DeltaTime / FrameAverageCount)).ToString("0.0") + " FPS";
    }
}
