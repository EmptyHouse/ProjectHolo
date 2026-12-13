using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

using EmptyHouseGames.ProjectHolo.Managers;

public class EHFadeInUI : MonoBehaviour
{
    private enum EOnAwakeBehavior
    {
        None,
        Fade_In,
        Fade_Out,
        // Holds the screen covered until every scene the level needs has loaded (EHGameInstance.IsSceneReadyToShow),
        // then reveals it. Used for the match scene, whose stage scene loads additively after it activates.
        Fade_Out_When_Scene_Ready,
    }

    [SerializeField] private bool DestroyOnFadeComplete;
    [SerializeField] private float DelayBeforeBeginFade;
    [SerializeField] 
    private Image FadeoutImage;

    [SerializeField]
    private EOnAwakeBehavior OnAwakeBehavior;

    [SerializeField] 
    private float TimeForFadeInSeconds = 1;

    [Tooltip("Colour the screen fades from/to. Only its RGB is used; the fade drives the alpha")]
    [SerializeField]
    private Color FadeColor = Color.black;

    [Header("Fade Out When Scene Ready")]
    [Tooltip("Rendered frames to wait after the scenes are ready before revealing, so the first frames of newly " +
             "loaded objects (Start, texture uploads) happen under the cover")]
    [SerializeField]
    private int SettleFramesBeforeReveal = 2;

    [Tooltip("Longest real time a single frame may advance the reveal. A load hitch can make one frame last a third " +
             "of a second, which would otherwise skip most of the fade")]
    [SerializeField]
    private float MaxRevealStepSeconds = 1f / 30f;

    [Tooltip("Safety net: reveal anyway after this many real seconds of waiting, so a scene opened without its stage " +
             "(e.g. played directly in the editor) never stays black")]
    [SerializeField]
    private float MaxSceneReadyWaitSeconds = 10;

    private Coroutine ActiveFade;

    private void Awake()
    {
        switch (OnAwakeBehavior)
        {
            case EOnAwakeBehavior.Fade_In:
                FadeIn(TimeForFadeInSeconds);
                break;
            case EOnAwakeBehavior.Fade_Out:
                FadeOut(TimeForFadeInSeconds);
                break;
            case EOnAwakeBehavior.Fade_Out_When_Scene_Ready:
                // Covered from the very first rendered frame
                SetAlpha(1);
                StartFade(FadeOutWhenSceneReadyCoroutine(TimeForFadeInSeconds));
                break;
        }
    }

    public void FadeIn(float TimeToFadeIn = 1)
    {
        StartFade(FadeoutCoroutine(TimeToFadeIn, false));
    }

    public void FadeOut(float TimeToFadeOut = 1)
    {
        StartFade(FadeoutCoroutine(TimeToFadeOut, true));
    }

    // Only one fade runs at a time: a new one replaces the old, so two never fight over the image
    private void StartFade(IEnumerator Fade)
    {
        if (ActiveFade != null)
        {
            StopCoroutine(ActiveFade);
        }
        ActiveFade = StartCoroutine(Fade);
    }

    private void SetAlpha(float Alpha)
    {
        FadeoutImage.color = new Color(FadeColor.r, FadeColor.g, FadeColor.b, Alpha);
    }

    private IEnumerator FadeoutCoroutine(float TimeToComplete, bool IsFadingOut)
    {
        if (DelayBeforeBeginFade > 0)
        {
            yield return new WaitForSecondsRealtime(DelayBeforeBeginFade);
        }
        float StartAlpha = IsFadingOut ? 1 : 0;
        float GoalAlpha = IsFadingOut ? 0 : 1;
        SetAlpha(StartAlpha);
        yield return null;

        float TimeThatHasPassed = 0;
        while (TimeThatHasPassed < TimeToComplete)
        {
            TimeThatHasPassed += Time.unscaledDeltaTime;
            SetAlpha(Mathf.Lerp(StartAlpha, GoalAlpha, TimeThatHasPassed / TimeToComplete));
            yield return null;
        }

        FinishFade(GoalAlpha);
    }

    /// <summary>
    /// Presentation only: runs on rendered frames in real time and never reads or changes simulation state, so it
    /// cannot affect tick timing or rollback.
    /// </summary>
    private IEnumerator FadeOutWhenSceneReadyCoroutine(float TimeToComplete)
    {
        SetAlpha(1);
        float TimeWaited = 0;
        while (TimeWaited < MaxSceneReadyWaitSeconds &&
               EHGameInstance.Instance && !EHGameInstance.Instance.IsSceneReadyToShow())
        {
            TimeWaited += Time.unscaledDeltaTime;
            yield return null;
        }
        if (TimeWaited >= MaxSceneReadyWaitSeconds)
        {
            Debug.LogWarning($"[{name}] Scene was not ready after {MaxSceneReadyWaitSeconds}s, revealing anyway");
        }
        for (int i = 0; i < SettleFramesBeforeReveal; ++i)
        {
            yield return null;
        }
        if (DelayBeforeBeginFade > 0)
        {
            yield return new WaitForSecondsRealtime(DelayBeforeBeginFade);
        }

        float TimeThatHasPassed = 0;
        while (TimeThatHasPassed < TimeToComplete)
        {
            TimeThatHasPassed += Mathf.Min(Time.unscaledDeltaTime, MaxRevealStepSeconds);
            SetAlpha(1 - TimeThatHasPassed / TimeToComplete);
            yield return null;
        }

        FinishFade(0);
    }

    private void FinishFade(float GoalAlpha)
    {
        SetAlpha(GoalAlpha);
        ActiveFade = null;
        if (DestroyOnFadeComplete)
        {
            Destroy(this.gameObject);
        }
    }
}
