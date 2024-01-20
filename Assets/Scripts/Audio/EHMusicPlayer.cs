using UnityEngine;

public class EHMusicPlayer : MonoBehaviour
{
    [SerializeField] private double ScheduledTimeDelay;
    [SerializeField] private AudioClip[] MusicSet;
    [SerializeField] private bool PlayRandomOrder;
    private int CurrentSetIndex;
    
    private AudioSource Source;

    private void Awake()
    {
        Source = GetComponent<AudioSource>();
        Source.loop = true;
        CurrentSetIndex = 0;
        if (MusicSet.Length == 0) return;
        BeginPlayMusic();
    }

    private void Start()
    {
        if (EHGameInstance.Instance.GameState)
        {
            EHGameInstance.Instance.GameState.OnCurrentGameStateChanged += OnGameStateChanged;
        }
    }

    private void OnDestroy()
    {
        if (EHGameInstance.Instance && EHGameInstance.Instance.GameState)
        {
            EHGameInstance.Instance.GameState.OnCurrentGameStateChanged -= OnGameStateChanged;
        }
    }

    private void BeginPlayMusic()
    {
        Source.clip = MusicSet[CurrentSetIndex];
        Source.PlayScheduled(ScheduledTimeDelay);
    }

    // Lower the volume of music if we are paused
    private void OnGameStateChanged(EHGameState.EMatchState MatchState)
    {
        switch (MatchState)
        {
            case EHGameState.EMatchState.GamePaused:
                Source.volume = .4f;
                return;
            default:
                Source.volume = 1.0f;
                return;
        }
    }
}
