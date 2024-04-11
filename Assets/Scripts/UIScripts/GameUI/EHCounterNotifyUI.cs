using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class EHCounterNotifyUI : MonoBehaviour
{
    private readonly int Anim_PlayNotify = Animator.StringToHash("CounterNotifyAnimation");
    private Animator NotifyAnimator;
    [SerializeField] private TMP_Text NotifyText;

    private void Awake()
    {
        NotifyAnimator = GetComponent<Animator>();
    }

    public void PlayNotifyAnimation()
    {
        NotifyAnimator.Play(Anim_PlayNotify, 0, 0f);
    }
}
