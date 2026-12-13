using System;
using UnityEngine;

[Obsolete("Use EHMusicPlayer instead. This is no longer being used")]
public class EHWorldMusic : MonoBehaviour
{
    [SerializeField]
    private AudioClip[] AudioClips;
    [SerializeField]
    private bool StopOnLeaveWorld = true;
    
    private void OnDestroy()
    {
        if (StopOnLeaveWorld)
        {
            
        }
    }
}
