using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHCheatComponent : MonoBehaviour
{
    private static EHCheatComponent instance;
    
    [SerializeField, Tooltip("Skips the intro sequence to test out in game mechanics faster")]
    private bool skipMatchIntro = false;

    public static bool SkipMatchIntro => instance && instance.skipMatchIntro;

    private void Awake()
    {
        if (!Application.isEditor)
        {
            Destroy(this.gameObject);
            return;
        }

        instance = this;
    }
}
