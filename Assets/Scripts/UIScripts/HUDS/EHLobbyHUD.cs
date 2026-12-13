using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace EmptyHouseGames.ProjectHolo.UI.HUD
{
    public class EHLobbyHUD : EHBaseHUD
    {
        [SerializeField]
        private TMP_Text VersionText;

        protected override void Awake()
        {
            base.Awake();
            VersionText.text = string.Format("Ver. {0}", Application.version);
            InputSystem.onDeviceChange += OnPlayerInputDeviceAdded;
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            InputSystem.onDeviceChange -= OnPlayerInputDeviceAdded;
        }
    
        private void OnPlayerInputDeviceAdded(InputDevice NewDevice, InputDeviceChange DeviceChange)
        {
            if (DeviceChange != InputDeviceChange.Added)
            {
                return;
            }
            UIPlayerController.UninitializePlayerInput();
            UIPlayerController.InitializePlayerInput(InputSystem.devices.ToArray());
        }
    }

}
