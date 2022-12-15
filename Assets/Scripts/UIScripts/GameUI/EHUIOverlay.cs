using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class EHUIOverlay : MonoBehaviour
{
    [Header("UI Members")] 
    [SerializeField]
    private TMP_Text RoundCountText;
    
    
    private readonly int Anim_MatchStart = Animator.StringToHash("GameIntro_Overlay");
    private readonly int Anim_RoundStart = Animator.StringToHash("RoundStart_Overlay");
    private readonly int Anim_RoundEnd = Animator.StringToHash("RoundEnd_Overlay");
    private readonly int Anim_RoundEndTransition = Animator.StringToHash("RoundTransition_Overlay");
    private Animator anim;

    private void Awake()
    {
        anim = GetComponent<Animator>();
    }

    public void OnMatchStateChanged(EHGameState.EMatchState MatchState)
    {
        switch (MatchState)
        {
            case EHGameState.EMatchState.Intro:
                anim.Play(Anim_MatchStart);
                return;
            case EHGameState.EMatchState.RoundStart:
                anim.Play(Anim_RoundStart);
                return;
            case EHGameState.EMatchState.EndRound:
                anim.Play(Anim_RoundEnd);
                return;
            case EHGameState.EMatchState.EndRoundTransition:
                anim.Play(Anim_RoundEndTransition);
                return;
        }
    }
}
