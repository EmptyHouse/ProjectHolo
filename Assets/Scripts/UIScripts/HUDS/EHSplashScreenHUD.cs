using System.Collections;
using EmptyHouseGames.ProjectHolo.Managers;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EmptyHouseGames.ProjectHolo.UI.HUD
{
    public class EHSplashScreenHUD : EHBaseHUD
    {
        private Animator SplashScreenAnimator;
        [SerializeField]
        private Animator StartButtonAnimator;
        
        [SerializeField] 
        private SceneField MainMenuScene;
        private EHFadeInUI FadeIn;
        private bool IsTransitioning;
    
        protected override void Awake()
        {
            base.Awake();
            OnSubmitButtonDel += BeginLoadMainMenu;
            OnConfirmButtonDel += BeginLoadMainMenu;
            FadeIn = GetComponentInChildren<EHFadeInUI>();
            InputSystem.onDeviceChange += OnPlayerInputDeviceAdded;
        }
    
        protected override void OnDestroy()
        {
            base.OnDestroy();
            InputSystem.onDeviceChange -= OnPlayerInputDeviceAdded;
        }
    
        private void BeginLoadMainMenu()
        {
            if (IsTransitioning) return;
            EHGameInstance.Instance.Player1InputDevice = UIPlayerController.LastUsedDevice;
            StartCoroutine(BeginLoadMainMenuCoroutine());
        }
    
        private IEnumerator BeginLoadMainMenuCoroutine()
        {
            IsTransitioning = true;
            AudioComponent.PlaySoundFX(AudioSubmit);
            StartButtonAnimator.Play("SplashStartLoad");
            yield return new WaitForSeconds(.3f);
            FadeIn.FadeIn(.5f);
            yield return new WaitForSeconds(.5f);
            EHGameInstance.Instance.LoadLevel(MainMenuScene);
        }
    
        private void OnPlayerInputDeviceAdded(InputDevice NewDevice, InputDeviceChange DeviceChange)
        {
            if (DeviceChange != InputDeviceChange.Added)
            {
                return;
            }
            UIPlayerController.UninitializePlayerInput();
            UIPlayerController.InitializePlayerInput(InputSystem.devices.ToArray());
        }
    }
}