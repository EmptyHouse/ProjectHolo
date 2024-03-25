using UnityEngine;


namespace EmptyHouseGames.ProjectHolo.Music
{
    public class EHGlobalMusicPlayer : MonoBehaviour
    {
        private static EHGlobalMusicPlayer instance;

        public static EHGlobalMusicPlayer Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = GameObject.FindObjectOfType<EHGlobalMusicPlayer>();
                }
                return instance;
            }
        }
        
        [SerializeField] private AudioClip MusicClip;
        private int CurrentSetIndex;
    
        private AudioSource Source;

        private void Awake()
        {
            if (instance != null) return;
            instance = this;
            Source = GetComponent<AudioSource>();
            Source.loop = true;
            CurrentSetIndex = 0;
            if (MusicClip == null) return;
        }

        public void BeginPlayMusic(AudioClip MusicClip, double ScheduledTimeDelay = 0)
        {
            if (MusicClip == Source.clip && Source.isPlaying)
            {
                return;
            }
            
            Source.clip = MusicClip;
            Source.PlayScheduled(ScheduledTimeDelay);
        }

        public void StopMusic()
        {
            Source.Stop();
        }

        public void SetAudioSourceVolume(float Volume)
        {
            Source.volume = Volume;
        }
    }
}

