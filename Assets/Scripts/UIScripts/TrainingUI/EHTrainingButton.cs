using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class EHTrainingButton : MonoBehaviour
{
    private readonly int ButtonPressedAnimationHash = Animator.StringToHash("TrainingButtonPressed");
    [SerializeField] private Image ButtonIcon;
    [SerializeField] private Sprite ButtonHeldSprite;
    [SerializeField] private Sprite ButtonReleasedSprite;
    private bool CachedIsButtonHeld = false;
    private Animator Anim;
    

    private void Awake()
    {
        UpdateButtonOn(false, true);
        Anim = GetComponent<Animator>();
    }

    public void UpdateButtonOn(bool IsButtonHeld, bool ForceUpdate = false)
    {
        if (!gameObject.activeInHierarchy) return;
        if (CachedIsButtonHeld == IsButtonHeld && !ForceUpdate) return;
        
        CachedIsButtonHeld = IsButtonHeld;
        ButtonIcon.sprite = IsButtonHeld ? ButtonHeldSprite : ButtonReleasedSprite;
        if (IsButtonHeld)
            Anim.Play(ButtonPressedAnimationHash);
    }
}
