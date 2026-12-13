using EmptyHouseGames.ProjectHolo.Controllers;
using EmptyHouseGames.ProjectHolo.Managers;
using TMPro;
using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.UI.Training
{
    public class EHTrainingUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text RecordingText;
        [SerializeField] private TMP_Text FrameCountText;
        private EHTrainingController TrainingController;
        private int MaxFrames;
    
        private void Start()
        {
            InitializeTrainingUI();
        }
    
        private void Update()
        {
            FrameCountText.text = $"{TrainingController.GetRecordingIndex():000}/{MaxFrames:000}";
        }
    
        private void InitializeTrainingUI()
        {
            if (EHGameInstance.Instance.GameState is EHTrainingGameState TrainingGameState)
            {
                TrainingController = TrainingGameState.GetTrainingController();
            }
    
            if (TrainingController != null)
            {
                TrainingController.OnRecordingStateUpdated += OnRecordingStateUpdated;
            }
            this.gameObject.SetActive(false);
        }
    
        private void OnRecordingStateUpdated(ERecordingState RecordingState)
        {
            switch (RecordingState)
            {
                case ERecordingState.None: this.gameObject.SetActive(false);
                    return;
                case ERecordingState.Recording:
                    RecordingText.text = "Recording";
                    MaxFrames = TrainingController.GetMaxRecordingTime();
                    break;
                case ERecordingState.Playback:
                    RecordingText.text = "Playback";
                    MaxFrames = TrainingController.GetPlaybackLength();
                    break;
            }
            this.gameObject.SetActive(true);
        }
    }

}
