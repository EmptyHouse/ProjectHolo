using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class EHFadeInUI : MonoBehaviour
{
    private enum EOnAwakeBehavior
    {
        None,
        Fade_In,
        Fade_Out,
    }

    [SerializeField] private bool DestroyOnFadeComplete;
    [SerializeField] private float DelayBeforeBeginFade;
    [SerializeField] 
    private Image FadeoutImage;

    [SerializeField]
    private EOnAwakeBehavior OnAwakeBehavior;

    [SerializeField] 
    private float TimeForFadeInSeconds = 1;

    private bool IsFading = false;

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
        }
    }

    public void FadeIn(float TimeToFadeIn = 1)
    {
        StartCoroutine(FadeoutCoroutine(TimeToFadeIn, false));
    }

    public void FadeOut(float TimeToFadeOut = 1)
    {
        StartCoroutine(FadeoutCoroutine(TimeToFadeOut, true));
    }

    private IEnumerator FadeoutCoroutine(float TimeToComplete, bool IsFadingOut)
    {
        if (DelayBeforeBeginFade > 0)
        {
            yield return new WaitForSeconds(DelayBeforeBeginFade);
        }
        IsFading = false; // do this to cancel other fading processes
        FadeoutImage.color = new Color(0, 0, 0, IsFadingOut ? 1 : 0);
        yield return null;
        IsFading = true;
        
        float TimeThatHasPassed = 0;
        float StartAlpha = IsFadingOut ? 1 : 0;
        float GoalAlpha = IsFadingOut ? 0 : 1;
        while (TimeThatHasPassed < TimeToComplete && IsFading)
        {
            TimeThatHasPassed += Time.deltaTime;
            FadeoutImage.color =
                new Color(0, 0, 0, Mathf.Lerp(StartAlpha, GoalAlpha, TimeThatHasPassed / TimeToComplete));
            yield return null;
        }

        FadeoutImage.color = new Color(0, 0, 0, GoalAlpha);
        if (DestroyOnFadeComplete)
        {
            Destroy(this.gameObject);
        }
    }
}
