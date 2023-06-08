using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
/// <summary>
/// Use this audio component for in gameplay soundfx. This will manage sounds for rollback as well
/// </summary>
public class EHAudioActorComponent : EHActorComponent, ISerializable
{
    #region const variales
    public const string DashSoundFX = "Dash";
    public const string HitConfirmSoundFX = "HitConfirm";
    public const string HitBlockSoundFX = "HitBlock";
    public const string JumpSoundFX = "Jump";
    #endregion const variables
    
    
    private AudioSource AssociatedAudioSource;
    [SerializeField] 
    private List<EHAudioSoundFX> SoundFXList;

    private Dictionary<string, int> LookUpAudioDictionary = new Dictionary<string, int>();

    protected override void Awake()
    {
        base.Awake();
        AssociatedAudioSource = GetComponent<AudioSource>();
        InitializeAudio();
    }
    
    public void PlayAudioClipById(string AudioId)
    {
        EHAudioSoundFX SoundFXObj = GetAudioSoundFX(AudioId);
        if (SoundFXObj == null)
        {
            Debug.LogWarning("Dis no find SoundFX with ID: " + AudioId);
            return;
        }
        StopAudio();
        FAudioData AudioData = SoundFXObj.GetAudioData();
        AssociatedAudioSource.clip = AudioData.Clip;
        AssociatedAudioSource.volume = AudioData.Volume;
        AssociatedAudioSource.pitch = AudioData.Pitch;
        AssociatedAudioSource.loop = AudioData.IsLooping;
        AssociatedAudioSource.Play();
    }

    public void StopAudio()
    {
        AssociatedAudioSource.Stop();
    }

    private void InitializeAudio()
    {
        for (int i = 0; i < SoundFXList.Count; ++i)
        {
            EHAudioSoundFX SoundFXObj = SoundFXList[i];
            if (SoundFXObj != null)
            {
                if (LookUpAudioDictionary.ContainsKey(SoundFXObj.AudioId))
                {
                    Debug.LogWarning("There is a duplicated Id: " + SoundFXObj.AudioId);
                    continue;
                }

                if (string.IsNullOrEmpty(SoundFXObj.AudioId))
                {
                    Debug.LogWarning("Invalid Id: " + SoundFXObj.AudioId);
                }
                LookUpAudioDictionary.Add(SoundFXObj.AudioId, i);
            }
        }
    }

    private EHAudioSoundFX GetAudioSoundFX(string AudioId)
    {
        return LookUpAudioDictionary.ContainsKey(AudioId) ? SoundFXList[LookUpAudioDictionary[AudioId]] : null;
    }
    
    public EHStateHolder SaveStateHolder()
    {
        return null;
    }

    public void LoadStateHolder(EHStateHolder ReloadState)
    {
    }
}
