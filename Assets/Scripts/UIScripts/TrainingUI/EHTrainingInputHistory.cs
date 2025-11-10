using EmptyHouseGames.ProjectHolo.Controllers;
using EmptyHouseGames.ProjectHolo.Managers;
using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.UI.Training
{
    public class EHTrainingInputHistory : MonoBehaviour
    {
        private const int MaxTrainingInputs = 11;
        [SerializeField]
        private EHTrainingInput TrainingInputPrefab;
        private EHTrainingInput[] TrainingInputs;
        private int CurrentIndex;

        private EHBaseController CachedPlayerOneController;

        private void Start()
        {
            InitializeControllerSetup();
            CurrentIndex = -1;
            TrainingInputs = new EHTrainingInput[MaxTrainingInputs];
            for (int i = 0; i < TrainingInputs.Length; ++i)
            {
                TrainingInputs[i] = Instantiate(TrainingInputPrefab, transform);
                TrainingInputs[i].gameObject.SetActive(false);
            }
            EHGameUserSettings Settings = EHGameInstance.Instance.GetGameUserSettings();
            Settings.OnTrainingOptionsChanged += OnTrainingOptionsChanged;
            OnTrainingOptionsChanged();
        }

        private void OnDestroy()
        {
            if (EHGameInstance.Instance)
            {
                EHGameUserSettings Settings = EHGameInstance.Instance.GetGameUserSettings();
                if (Settings)
                {
                    Settings.OnTrainingOptionsChanged -= OnTrainingOptionsChanged;
                }
            }
        }

        private void InitializeControllerSetup()
        {
            int Index = EHGameInstance.Instance.Player1InputDevice == null ? 1 : 0;
            CachedPlayerOneController = EHGameInstance.Instance.GameState.GetPlayerControllerByIndex(Index);
            CachedPlayerOneController.OnButtonPressedEvent += OnInputUpdated;
            CachedPlayerOneController.OnButtonReleasedEvent += OnInputUpdated;
        }
    
    
        private void OnInputUpdated(EHPlayerController.EButtonInput ButtonInput)
        {
            ButtonInput = CachedPlayerOneController.CurrentInput;
            CurrentIndex = (CurrentIndex + 1) % MaxTrainingInputs;
            if (!TrainingInputs[CurrentIndex].gameObject.activeSelf) TrainingInputs[CurrentIndex].gameObject.SetActive(true);
        
            TrainingInputs[CurrentIndex].SetupFromInput(ButtonInput);
            for (int i = 0; i < TrainingInputs.Length; ++i)
            {
                TrainingInputs[EHMath.Mod(CurrentIndex - i, MaxTrainingInputs)].GetRectTransform().anchoredPosition = new Vector2(0, i * -8);
            }
        }

        private void OnTrainingOptionsChanged()
        {
            EHGameUserSettings Settings = EHGameInstance.Instance.GetGameUserSettings();
            gameObject.SetActive(Settings.GetShowTrainingInputHistory());
        }
    }
}