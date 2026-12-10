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
    
        [Header("Rollback Test")]
        [SerializeField, Tooltip("While in a local or training match, repeatedly rolls back and replays frames and " +
                                 "checks the game state comes out the same. Mismatches are logged as errors naming the " +
                                 "objects and fields that differ. Sounds will play more than once while this is on.")]
        private bool rollbackTestEnabled = false;

        [SerializeField, Tooltip("How many frames to roll back each test. Online play rolls back roughly 1-8 frames")]
        [Range(1, 30)]
        private int rollbackTestFrames = 7;

        [SerializeField, Tooltip("Run the test every N frames. 1 = every frame (slowest, catches the most)")]
        [Min(1)]
        private int rollbackTestInterval = 1;

        [SerializeField, Tooltip("Pause the editor on the first mismatch so you can inspect the scene")]
        private bool rollbackTestBreakOnFailure = false;

        [SerializeField, Tooltip("While the rollback test runs, measure how long each serializable type takes to save " +
                                 "and load (and what it allocates) and log the most expensive types to the console")]
        private bool rollbackCostReport = false;

        [SerializeField, Tooltip("Log the cost report every N saves. The rollback test saves about 8 times per frame")]
        [Min(10)]
        private int rollbackCostReportSaves = 2000;

        public static bool SkipMatchIntro => instance && instance.skipMatchIntro;
        public static bool RollbackTestEnabled => instance && instance.rollbackTestEnabled;
        public static int RollbackTestFrames => instance ? instance.rollbackTestFrames : 7;
        public static int RollbackTestInterval => instance ? instance.rollbackTestInterval : 1;
        public static bool RollbackTestBreakOnFailure => instance && instance.rollbackTestBreakOnFailure;
        public static bool RollbackCostReport => instance && instance.rollbackCostReport;
        public static int RollbackCostReportSaves => instance ? instance.rollbackCostReportSaves : 2000;
    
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
