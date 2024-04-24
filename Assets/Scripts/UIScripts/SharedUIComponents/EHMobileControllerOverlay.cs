using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class EHMobileControllerOverlay : MonoBehaviour
{
    [SerializeField] private EventSystem AssociatedEventSystem;
    
    private void Awake()
    {
        if (Application.platform != RuntimePlatform.Android && !Application.isEditor)
        {
            Destroy(this.gameObject);
            return;
        }

        DontDestroyOnLoad(this.gameObject);
    }
}
