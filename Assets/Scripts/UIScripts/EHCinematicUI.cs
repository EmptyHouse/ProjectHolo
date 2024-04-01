using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHCinematicUI : MonoBehaviour
{
    public enum ECinematicState
    {
        Intro,
        Outro,
        None,
    }
    
    private int TotalFramesPassed;
    private int FramesInAnimation;
    [SerializeField]
    private AnimationClip IntroAnimationClip;
    [SerializeField]
    private AnimationClip OutroAnimationClip;

    private int AnimationClipId;
    private ECinematicState CurrentState;
    private Animator CinematicScreenAnimator;

    private void Awake()
    {
        CinematicScreenAnimator = GetComponent<Animator>();
    }

    public void SetState(ECinematicState CinematicState)
    {
        CurrentState = CinematicState;
        TotalFramesPassed = 0;
        switch (CinematicState)
        {
            case ECinematicState.Intro:
                FramesInAnimation = Mathf.RoundToInt(IntroAnimationClip.length / EHTime.FixedDeltaTime);
                AnimationClipId = Animator.StringToHash(IntroAnimationClip.name);
                break;
            case ECinematicState.Outro:
                FramesInAnimation = Mathf.RoundToInt(OutroAnimationClip.length / EHTime.FixedDeltaTime);
                AnimationClipId = Animator.StringToHash(OutroAnimationClip.name);
                break;
            case ECinematicState.None:
                FramesInAnimation = 1;
                AnimationClipId = Animator.StringToHash(IntroAnimationClip.name);
                UpdateCinematic();
                break;
        }
    }

    public void UpdateCinematic()
    {
        CinematicScreenAnimator.Play(AnimationClipId,0, (float)TotalFramesPassed / FramesInAnimation);
        CinematicScreenAnimator.Update(0);
        TotalFramesPassed++;
    }
}
