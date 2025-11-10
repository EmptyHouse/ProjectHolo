using System.Collections.Generic;
using UnityEngine;


namespace EmptyHouseGames.ProjectHolo.Audio {
    [RequireComponent(typeof(AudioSource))]
    public class EHAudioComponent : MonoBehaviour
    {
        private AudioSource audioSource;
        [SerializeField] private List<EHAudioSoundFX> SoundFXList;

        private void Awake()
        {
            audioSource = GetComponent<AudioSource>();
        }

        public void PlaySoundFX(string SoundFXId)
        {
            EHAudioSoundFX SoundFX = GetAudioSoundFX(SoundFXId);
            if (SoundFX == null)
            {
                Debug.LogWarning("Did not find SoundFX with ID: " + SoundFXId);
                return;
            }

            StopCurrentSoundFX();

            FAudioData AudioData = SoundFX.GetAudioData();
            audioSource.clip = AudioData.Clip;
            audioSource.volume = AudioData.Volume;
            audioSource.pitch = AudioData.Pitch;
            audioSource.loop = AudioData.IsLooping;
            audioSource.Play();
        }

        public void StopCurrentSoundFX()
        {
            audioSource.Stop();
        }

        private EHAudioSoundFX GetAudioSoundFX(string SoundFxId)
        {
            foreach (EHAudioSoundFX AudioSoundFX in SoundFXList)
            {
                if (AudioSoundFX.AudioId == SoundFxId)
                {
                    return AudioSoundFX;
                }
            }

            return null;
        }
    }
}


