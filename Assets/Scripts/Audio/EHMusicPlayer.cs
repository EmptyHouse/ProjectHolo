using EmptyHouseGames.ProjectHolo.Managers;
using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.Audio
{
    public class EHMusicPlayer : MonoBehaviour
    {
        [SerializeField] private double ScheduledTimeDelay;
        [SerializeField] private AudioClip[] MusicSet;
        private int CurrentSetIndex;
    
        private AudioSource Source;

        private void Start()
        {
            if (EHGameInstance.Instance == null)
            {
                return;
            }
            if (EHGameInstance.Instance.GameState)
            {
                EHGameInstance.Instance.GameState.OnCurrentGameStateChanged += OnGameStateChanged;
            }

            if (MusicSet.Length > 0)
            {
                EHGlobalMusicPlayer.Instance.BeginPlayMusic(MusicSet[0], ScheduledTimeDelay);
            }
            else
            {
                EHGlobalMusicPlayer.Instance.StopMusic();
            }
        }

        private void OnDestroy()
        {
            if (EHGameInstance.Instance && EHGameInstance.Instance.GameState)
            {
                EHGameInstance.Instance.GameState.OnCurrentGameStateChanged -= OnGameStateChanged;
            }
        }

        // Lower the volume of music if we are paused
        private void OnGameStateChanged(EHGameState.EMatchState MatchState, EHGameState.EMatchState OldMatchState)
        {
            switch (MatchState)
            {
                case EHGameState.EMatchState.GamePaused:
                    EHGlobalMusicPlayer.Instance.SetAudioSourceVolume(0.4f);
                    return;
                default:
                    EHGlobalMusicPlayer.Instance.SetAudioSourceVolume(1.0f);
                    return;
            }
        }
    }
}

