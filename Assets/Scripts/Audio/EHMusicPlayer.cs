using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.Music
{
    public class EHMusicPlayer : MonoBehaviour
    {
        [SerializeField] private double ScheduledTimeDelay;
        [SerializeField] private AudioClip[] MusicSet;
        [SerializeField] private bool StopMusicOnExit = false;
        [SerializeField] private bool PlayRandomOrder;
        private int CurrentSetIndex;
    
        private AudioSource Source;

        private void Start()
        {
            if (EHGameInstance.Instance == null) return;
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

            // if (StopMusicOnExit)
            // {
            //     EHGlobalMusicPlayer.Instance.StopMusic();
            // }
        }

        // Lower the volume of music if we are paused
        private void OnGameStateChanged(EHGameState.EMatchState MatchState)
        {
            switch (MatchState)
            {
                case EHGameState.EMatchState.GamePaused:
                    EHGlobalMusicPlayer.Instance.SetAudioSourceVolume(.4f);
                    return;
                default:
                    EHGlobalMusicPlayer.Instance.SetAudioSourceVolume(1.0f);
                    return;
            }
        }
    }
}

