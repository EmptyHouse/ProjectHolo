using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace EmptyHouseGames.ProjectHolo.Audio
{
    [CreateAssetMenu(fileName = "AudioFX", menuName = "ScriptableObjects/AudioFX", order = 1)]
    public class EHAudioSoundFX : ScriptableObject
    {
        public string AudioId => audioId;
        [SerializeField]
        private string audioId;
        [SerializeField]
        private List<EHAudioClipFrequency> AudioClipList;
        [SerializeField, Range(0f, 1f)]
        private float MinVolume = 1f;
        [SerializeField, Range(0f, 1f)]
        private float MaxVolume = 1f;
        [SerializeField, Range(0f, 3f)] 
        private float MinPitch = 1f;
        [SerializeField, Range(0f, 3f)] 
        private float MaxPitch = 1f;
        [SerializeField]
        private bool IsLooping;

        private void OnValidate()
        {
            if (MinVolume > MaxVolume) MinVolume = MaxVolume;
            if (MaxVolume < MinVolume) MaxVolume = MinVolume;
            if (MinPitch > MaxPitch) MinPitch = MaxPitch;
            if (MaxPitch < MinPitch) MaxPitch = MinPitch;
        }

        public FAudioData GetAudioData()
        {
            return new FAudioData
            {
                Clip = GetRandomAudioClip(),
                Volume = Random.Range(MinVolume, MaxVolume),
                Pitch = Random.Range(MinPitch, MaxPitch),
                IsLooping = IsLooping
            };
        }

        private AudioClip GetRandomAudioClip()
        {
            if (AudioClipList.Count == 0) return null;
            if (AudioClipList.Count == 1) return AudioClipList[0].Clip;
            
            int Total = 0;
            foreach (EHAudioClipFrequency ClipFrequency in AudioClipList)
            {
                Total += ClipFrequency.Frequency;
            }
            int RandomValue = Random.Range(0, Total);
            foreach (EHAudioClipFrequency ClipFrequency in AudioClipList)
            {
                RandomValue -= ClipFrequency.Frequency;
                if (RandomValue <= 0)
                {
                    return ClipFrequency.Clip;
                }
            }

            return null;
        }

        [System.Serializable]
        private class EHAudioClipFrequency
        {
            public AudioClip Clip;
            public ushort Frequency = 100;
        }
    }

    public struct FAudioData
    {
        public AudioClip Clip;
        public float Volume;
        public float Pitch;
        public bool IsLooping;
    }
}
