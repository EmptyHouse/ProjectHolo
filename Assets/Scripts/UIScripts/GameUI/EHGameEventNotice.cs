using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class EHGameEventNotice : MonoBehaviour
{
    private readonly int Anim_EventNoticeShow = Animator.StringToHash("EventNoticeShow");
    
    private Animator Anim;
    [SerializeField] 
    private TMP_Text EventNoticeText;

    private void Awake()
    {
        Anim = GetComponent<Animator>();
    }

    public void InitializeBindCharacter(EHPlayableCharacter Character)
    {
        Character.CharacterController.PlayerState.OnEventNotice += OnEventNoticeType;
    }

    public void OnEventNoticeType(EEventNoticeType EventNoticeType)
    {
        string TextToDisplay = "";
        switch (EventNoticeType)
        {
            case EEventNoticeType.Counter:
                TextToDisplay = "Counter";
                break;
            case EEventNoticeType.ThrowBreak:
                TextToDisplay = "Break!";
                break;
        }

        EventNoticeText.text = TextToDisplay;
        Anim.Play(Anim_EventNoticeShow);
    }
}
