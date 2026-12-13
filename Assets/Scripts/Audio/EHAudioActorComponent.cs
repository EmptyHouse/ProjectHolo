using System.Collections.Generic;
using UnityEngine;

using EmptyHouseGames.ProjectHolo.CharacterComponent;
using EmptyHouseGames.ProjectHolo.Managers;

namespace EmptyHouseGames.ProjectHolo.Audio
{
    [RequireComponent(typeof(AudioSource))]
/// <summary>
/// Use this audio component for in gameplay soundfx. This will manage sounds for rollback as well
/// </summary>
public class EHAudioActorComponent : EHActorComponent
{
    #region const variales
    public const string DashSoundFX = "Dash";
    public const string HitConfirmSoundFX = "HitConfirm";
    public const string HitConfirmPenaltyFX = "penalty";
    public const string HitBlockSoundFX = "HitBlock";
    public const string JumpSoundFX = "Jump";
    #endregion const variables
    
    private AudioSource AssociatedAudioSource;
    [SerializeField] 
    private List<EHAudioSoundFX> SoundFXList;

    private Dictionary<string, int> LookUpAudioDictionary = new Dictionary<string, int>();
    private bool IsRollingBack;
    // The last sound we started and when. Not saved for rollback: it describes what the player heard, not the match
    private EHAudioSoundFX LastPlayedFX;
    private double LastPlayedTime;

    protected override void Awake()
    {
        base.Awake();
        AssociatedAudioSource = GetComponent<AudioSource>();
        // Otherwise an object switched back on by a rollback or the spawn pool would replay its last sound
        AssociatedAudioSource.playOnAwake = false;
        InitializeAudio();
        BindIfNetworkedType(true);
    }

    private void OnDestroy()
    {
        BindIfNetworkedType(false);
    }

    [EmptyHouseGames.ProjectHolo.Animation.EHCosmeticEvent]
    public void PlayAudioClipById(string AudioId)
    {
        EHAudioSoundFX SoundFXObj = GetAudioSoundFX(AudioId);
        if (SoundFXObj == null)
        {
            Debug.LogWarning("Dis no find SoundFX with ID: " + AudioId);
            return;
        }
        PlayAudioClip(SoundFXObj);
    }

    public void PlayAudioClip(EHAudioSoundFX AudioFX)
    {
        // Sounds for replayed frames already played the first time around
        if (IsRollingBack || EHLocalGameMode.IsResimulatingFrame)
        {
            ResumeInterruptedAudio(AudioFX);
            return;
        }

        StopAudio();
        FAudioData AudioData = AudioFX.GetAudioData();
        AssociatedAudioSource.clip = AudioData.Clip;
        AssociatedAudioSource.volume = AudioData.Volume;
        AssociatedAudioSource.pitch = AudioData.Pitch;
        AssociatedAudioSource.loop = AudioData.IsLooping;
        AssociatedAudioSource.Play();
        LastPlayedFX = AudioFX;
        LastPlayedTime = AudioSettings.dspTime;
    }

    /// <summary>
    /// Rolling back to before an object was spawned switches it off, which cuts off the sound it made when it spawned.
    /// When the replay spawns it again, pick the sound back up from where it would be by now.
    /// </summary>
    private void ResumeInterruptedAudio(EHAudioSoundFX AudioFX)
    {
        AudioClip Clip = AssociatedAudioSource.clip;
        if (AudioFX != LastPlayedFX || Clip == null || AssociatedAudioSource.isPlaying) return;

        double ClipTime = (AudioSettings.dspTime - LastPlayedTime) * AssociatedAudioSource.pitch;
        if (ClipTime >= Clip.length && !AssociatedAudioSource.loop) return; // It had already finished
        AssociatedAudioSource.Play();
        AssociatedAudioSource.time = (float)(ClipTime % Clip.length);
    }

    public void StopAudio()
    {
        if (EHLocalGameMode.IsResimulatingFrame) return;
        AssociatedAudioSource.Stop();
        LastPlayedFX = null;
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

    private void BindIfNetworkedType(bool IsBinding)
    {
        // if (EHGameInstance.Instance.IsGameModeTypeSelected(EGameModeType.Networked))
        // {
        //     EHNetworkedGameMode_Rollback NetworkedGameMode = EHGameInstance.Instance.GameMode as EHNetworkedGameMode_Rollback;
        //     if (IsBinding)
        //     {
        //         NetworkedGameMode.OnRollbackStateChanged += OnRollbackStateChanged;
        //     }
        //     else
        //     {
        //         NetworkedGameMode.OnRollbackStateChanged -= OnRollbackStateChanged;
        //     }
        // }
    }

    private void OnRollbackStateChanged(bool IsRollingBack)
    {
        this.IsRollingBack = IsRollingBack;
    }
}
}

