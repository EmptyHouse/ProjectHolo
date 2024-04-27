// #if !PLATFORM_WEBGL
// using System;
// using System.Collections;
// using UnityEngine;
// using Steamworks;
// using UnityEngine.InputSystem;
//
// public class EHSteamworksManager : MonoBehaviour
// {
//     public static EHSteamworksManager Instance
//     {
//         get => instance;
//     }
//     private static EHSteamworksManager instance;
//     
//     #region monobehaviour methods
//
//     private void Awake()
//     {
//         if (Application.platform != RuntimePlatform.WindowsEditor &&
//             Application.platform != RuntimePlatform.WindowsPlayer)
//         {
//             Destroy(this);
//             return;
//         }
//         if (instance == null)
//         {
//             instance = this;
//         }
//     }
//
//     #endregion monobehaviour methods
// }
// #endif