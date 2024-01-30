using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHWorldMusic : MonoBehaviour
{
    [SerializeField]
    private AudioClip[] AudioClips;
    [SerializeField]
    private bool StopOnLeaveWorld = true;
    
    private void Start()
    {
        
    }

    private void OnDestroy()
    {
        if (StopOnLeaveWorld)
        {
            
        }
    }
}
