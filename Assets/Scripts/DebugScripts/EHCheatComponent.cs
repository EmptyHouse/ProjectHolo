using EmptyHouseGames.ProjectHolo.Controllers;
using EmptyHouseGames.ProjectHolo.Managers;
using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.Debugging
{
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
    
        [SerializeField] 
        private bool displayPositions = false;
    
        public static bool SkipMatchIntro => instance && instance.skipMatchIntro;
    
        private void Awake()
        {
            if (!Application.isEditor)
            {
                Destroy(this);
                return;
            }
    
            instance = this;
        }
    
        private void Update()
        {
            // if (Gamepad.current != null && (Gamepad.current[GamepadButton.Select].wasPressedThisFrame))
            // {
            //     Debug.Break();
            // }
        }
    
        private void FixedUpdate()
        {
            if (displayPositions)
            {
                foreach (EHBaseController controller in EHGameInstance.Instance.GameState.PlayerControllers)
                {
                    EHDebugUI.Instance.PrintMessage(controller.PossessedCharacter.r_Position.ToString());
                }
            }
        }
    }
}
