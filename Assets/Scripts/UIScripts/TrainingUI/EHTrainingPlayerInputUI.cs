using EmptyHouseGames.ProjectHolo.Controllers;
using EmptyHouseGames.ProjectHolo.Managers;
using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.UI.Training
{
    public class EHTrainingPlayerInputUI : MonoBehaviour
    {
        [SerializeField] private EHTrainingJoystickUI JoystickUI;
        [SerializeField] private EHTrainingButton LightAttackButton;
        [SerializeField] private EHTrainingButton MediumAttackButton;
        [SerializeField] private EHTrainingButton HeavyAttackButton;
        [SerializeField] private EHTrainingButton SpecialAttackButton;

        private EHBaseController CachedPlayerOneController;

        private void Start()
        {
            InitializeController();
            EHGameUserSettings Settings = EHGameInstance.Instance.GetGameUserSettings();
            Settings.OnTrainingOptionsChanged += OnTrainingUserSettingsChanged;
            OnTrainingUserSettingsChanged();
        }

        private void OnDestroy()
        {
            if (EHGameInstance.Instance)
            {
                EHGameUserSettings Settings = EHGameInstance.Instance.GetGameUserSettings();
                if (Settings)
                {
                    Settings.OnTrainingOptionsChanged -= OnTrainingUserSettingsChanged;
                }
            }
        }

        private void InitializeController()
        {
            int Index = EHGameInstance.Instance.Player1InputDevice == null ? 1 : 0;
            CachedPlayerOneController = EHGameInstance.Instance.GameState.GetPlayerControllerByIndex(Index);
            CachedPlayerOneController.OnButtonPressedEvent += OnPlayerInputUpdated;
            CachedPlayerOneController.OnButtonReleasedEvent += OnPlayerInputUpdated;
        }
    
        private void OnPlayerInputUpdated(EHPlayerController.EButtonInput ButtonInput)
        {
            ButtonInput = CachedPlayerOneController.CurrentInput;
            JoystickUI.SetJoystickPosition(ButtonInput);
        
            LightAttackButton.UpdateButtonOn((ButtonInput & EHBaseController.EButtonInput.Light) != 0);
            MediumAttackButton.UpdateButtonOn((ButtonInput & EHBaseController.EButtonInput.Medium) != 0);
            HeavyAttackButton.UpdateButtonOn((ButtonInput & EHBaseController.EButtonInput.Heavy) != 0);
            SpecialAttackButton.UpdateButtonOn((ButtonInput & EHBaseController.EButtonInput.Special) != 0);
        
        }

        private void OnTrainingUserSettingsChanged()
        {
            EHGameUserSettings Settings = EHGameInstance.Instance.GetGameUserSettings();
            gameObject.SetActive(Settings.GetShowTrainingUserInput());
        }
    }
}