using EmptyHouseGames.ProjectHolo.Audio;
using UnityEngine;

namespace EmptyHouseGames.ProjectHolo
{
    public class TestSound : MonoBehaviour
    {
        private AudioSource audioSource;
        public EHAudioSoundFX AudioSoundFX;

        private void Awake()
        {
            audioSource = GetComponent<AudioSource>();
        }

        public void OnButtonPressed()
        {
            if (AudioSoundFX == null)
            {
                return;
            }
            audioSource.Stop();
            FAudioData AudioData = AudioSoundFX.GetAudioData();
            audioSource.clip = AudioData.Clip;
            audioSource.volume = AudioData.Volume;
            audioSource.pitch = AudioData.Pitch;
            audioSource.loop = AudioData.IsLooping;
            audioSource.Play();
        }
    }
}

