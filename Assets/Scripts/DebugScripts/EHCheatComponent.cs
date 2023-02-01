using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHCheatComponent : MonoBehaviour
{
    private static EHCheatComponent Instance
    {
        get
        {
            if (instance) return instance;
            instance = GameObject.FindObjectOfType<EHCheatComponent>();
            return instance;
        }
    }
    private static EHCheatComponent instance;
    
    [SerializeField, Tooltip("Skips the intro sequence to test out in game mechanics faster")]
    private bool skipMatchIntro = false;

    public static bool SkipMatchIntro => Instance && instance.skipMatchIntro;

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
