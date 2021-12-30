using UnityEngine.UI;
using UnityEngine;

public class EHFPSCounter : MonoBehaviour
{
    private const byte FrameAverageCount = 20;
    private byte CurrentFrameCount = 0;
    [SerializeField]
    private Text FPSCounterText;
    private float LastSavedTime;

    #region monobehaviour methods
    private void Start()
    {
        LastSavedTime = Time.time;
        SetTextFromCachedDeltaTime();
    }

    private void FixedUpdate()
    {
        ++CurrentFrameCount;
        if (CurrentFrameCount >= FrameAverageCount)
        {
            CurrentFrameCount = 0;
            SetTextFromCachedDeltaTime();
            LastSavedTime = Time.time;
        }
    }
    #endregion monobehaviour methods

    private void SetTextFromCachedDeltaTime()
    {
        FPSCounterText.text = (1f / ((Time.time - LastSavedTime) / FrameAverageCount)).ToString("0.0") + " FPS";
    }
}
