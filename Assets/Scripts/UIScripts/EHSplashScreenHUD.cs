using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHSplashScreenHUD : EHBaseHUD
{
    private Animator SplashScreenAnimator;
    [SerializeField]
    private Animator StartButtonAnimator;
    
    [SerializeField] 
    private SceneField MainMenuScene;
    private FadeInUI FadeIn;

    protected override void Awake()
    {
        base.Awake();
        OnSubmitButtonDel += BeginLoadMainMenu;
        FadeIn = GetComponentInChildren<FadeInUI>();
    }

    private void BeginLoadMainMenu()
    {
        StartCoroutine(BeginLoadMainMenuCoroutine());
    }

    private IEnumerator BeginLoadMainMenuCoroutine()
    {
        AudioComponent.PlaySoundFX(AudioSubmit);
        StartButtonAnimator.Play("SplashStartLoad");
        yield return new WaitForSeconds(.3f);
        FadeIn.FadeIn(.5f);
        yield return new WaitForSeconds(.5f);
        EHGameInstance.Instance.LoadLevel(MainMenuScene);
    }
}
