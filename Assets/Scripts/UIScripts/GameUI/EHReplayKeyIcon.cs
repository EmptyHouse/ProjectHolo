using EmptyHouseGames.ProjectHolo.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.UI;

namespace EmptyHouseGames.ProjectHolo.UI.Game
{
    /// <summary>
    /// Shows the button for one replay control: the gamepad button's icon, or the key's name on a blank key
    /// </summary>
    public class EHReplayKeyIcon : MonoBehaviour
    {
        [SerializeField] private Image KeyImage;
        [SerializeField] private TMP_Text KeyText;
        [Tooltip("Blank key the keyboard key's name is written on")]
        [SerializeField] private Sprite KeyboardKeySprite;
        [Tooltip("Path in ButtonKeybindTable, such as <Gamepad>/buttonSouth")]
        [SerializeField] private string GamepadPath;
        [SerializeField] private string KeyboardKeyName;

        public void SetControllerType(EControllerType ControllerType)
        {
            if (ControllerType == EControllerType.Keyboard)
            {
                KeyImage.sprite = KeyboardKeySprite;
                KeyText.text = KeyboardKeyName;
                return;
            }
            KeyText.text = "";
            EHInputBindingRow Row = EHGameInstance.Instance.DataTableManager.GetInputBindingTable().GetInputByPath(GamepadPath);
            if (Row != null) KeyImage.sprite = Row.GetSpriteByType(ControllerType);
        }

        /// <summary>
        /// Which set of button icons a device uses
        /// </summary>
        public static EControllerType GetControllerType(InputDevice Device)
        {
            return Device switch
            {
                Keyboard _ => EControllerType.Keyboard,
                DualShockGamepad _ => EControllerType.PlayStation,
                UnityEngine.InputSystem.XInput.XInputController _ => EControllerType.Xbox,
                _ => EControllerType.Default,
            };
        }
    }
}
