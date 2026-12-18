using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.Replay;
using EmptyHouseGames.ProjectHolo.UI.HUD;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EmptyHouseGames.ProjectHolo.UI.Game
{
    /// <summary>
    /// The replay's playback controls and what shows them: the speed or "Paused" in a corner, and a bar with the
    /// buttons that fades out a few seconds after the last press. Any device can use them. The playback state itself
    /// lives in EHReplayGameMode; this only reads it.
    /// </summary>
    public class EHReplayControlsScene : EHBaseScene
    {
        private const string PauseActionName = "Pause";
        private const string MenuActionName = "Menu";
        private const string SlowerActionName = "Slower";
        private const string FasterActionName = "Faster";
        private const string PauseMenuSceneName = "ReplayPauseMenu";

        [SerializeField] private InputActionAsset ReplayInput;

        [Header("Speed")]
        [Tooltip("Shown while the replay isn't at normal speed")]
        [SerializeField] private GameObject SpeedBadge;
        [SerializeField] private TMP_Text SpeedText;
        [SerializeField] private GameObject PausedBadge;

        [Header("Button bar")]
        [SerializeField] private CanvasGroup HintBar;
        [Tooltip("Shown while the replay plays")]
        [SerializeField] private GameObject PlayingHints;
        [Tooltip("Shown while the replay is paused")]
        [SerializeField] private GameObject PausedHints;
        [SerializeField] private EHReplayKeyIcon[] KeyIcons;
        [Tooltip("Seconds the bar stays after the last press, while playing. It always shows while paused")]
        [SerializeField] private float HintSeconds = 3;
        [SerializeField] private float HintFadeSeconds = .5f;

        [Header("Frame step")]
        [Tooltip("Seconds to hold before stepping repeats")]
        [SerializeField] private float StepRepeatDelay = .4f;
        [Tooltip("Seconds between steps while held")]
        [SerializeField] private float StepRepeatInterval = .1f;

        private InputActionAsset Actions;
        private InputAction PauseAction;
        private InputAction MenuAction;
        private InputAction SlowerAction;
        private InputAction FasterAction;

        private EHReplayGameMode GameMode;
        private float SecondsSinceLastPress;
        private float NextStepTime;
        private EControllerType ShownControllerType = (EControllerType)(-1);

        #region monobehaviour methods
        protected override void Awake()
        {
            base.Awake();
            // A copy, so enabling it and limiting its devices doesn't touch the asset
            Actions = Instantiate(ReplayInput);
            PauseAction = Actions.FindAction(PauseActionName, true);
            MenuAction = Actions.FindAction(MenuActionName, true);
            SlowerAction = Actions.FindAction(SlowerActionName, true);
            FasterAction = Actions.FindAction(FasterActionName, true);
        }

        private void OnDestroy()
        {
            if (Actions) Destroy(Actions);
        }

        private void Update()
        {
            if (!GameMode || !GameMode.CanControlPlayback())
            {
                SpeedBadge.SetActive(false);
                PausedBadge.SetActive(false);
                HintBar.alpha = 0;
                return;
            }
            // Real time, so the bar fades at the same pace whatever the replay's speed
            SecondsSinceLastPress += Time.unscaledDeltaTime;
            ReadInputs();
            Refresh();
        }
        #endregion monobehaviour methods

        #region override methods
        public override void OnShowScene()
        {
            base.OnShowScene();
            GameMode = EHGameInstance.Instance.GameMode as EHReplayGameMode;
            Actions.devices = EHGameInstance.GetAllValidDevices();
            Actions.Enable();
            SecondsSinceLastPress = 0;
            if (ShownControllerType < 0) SetControllerType(GetStartingDevice());
            Refresh();
        }

        public override void OnHideScene()
        {
            Actions.Disable();
            base.OnHideScene();
        }
        #endregion override methods

        private void ReadInputs()
        {
            if (PauseAction.WasPressedThisFrame())
            {
                OnPressed(PauseAction);
                GameMode.SetPlaybackPaused(!GameMode.IsPlaybackPaused());
            }
            if (MenuAction.WasPressedThisFrame())
            {
                OnPressed(MenuAction);
                // Hides this screen, so nothing else is read this frame
                AssociatedHUD.PushScene(PauseMenuSceneName);
                return;
            }
            if (SlowerAction.WasPressedThisFrame())
            {
                OnPressed(SlowerAction);
                if (!GameMode.IsPlaybackPaused()) GameMode.ChangePlaybackSpeed(-1);
            }
            if (FasterAction.WasPressedThisFrame())
            {
                OnPressed(FasterAction);
                if (GameMode.IsPlaybackPaused())
                {
                    GameMode.StepOneFrame();
                    NextStepTime = Time.unscaledTime + StepRepeatDelay;
                }
                else
                {
                    GameMode.ChangePlaybackSpeed(1);
                }
            }
            else if (GameMode.IsPlaybackPaused() && FasterAction.IsPressed() && Time.unscaledTime >= NextStepTime)
            {
                GameMode.StepOneFrame();
                NextStepTime = Time.unscaledTime + StepRepeatInterval;
            }
        }

        private void OnPressed(InputAction Action)
        {
            SecondsSinceLastPress = 0;
            if (Action.activeControl != null) SetControllerType(Action.activeControl.device);
        }

        private void Refresh()
        {
            bool IsPaused = GameMode && GameMode.IsPlaybackPaused();
            bool IsNormalSpeed = !GameMode || GameMode.IsNormalSpeed();
            PausedBadge.SetActive(IsPaused);
            SpeedBadge.SetActive(!IsPaused && !IsNormalSpeed);
            if (GameMode) SpeedText.text = GameMode.GetPlaybackSpeed().ToString();

            PlayingHints.SetActive(!IsPaused);
            PausedHints.SetActive(IsPaused);
            float FadeProgress = (SecondsSinceLastPress - HintSeconds) / HintFadeSeconds;
            HintBar.alpha = IsPaused ? 1 : 1 - Mathf.Clamp01(FadeProgress);
        }

        private void SetControllerType(InputDevice Device)
        {
            EControllerType ControllerType = EHReplayKeyIcon.GetControllerType(Device);
            if (ControllerType == ShownControllerType) return;
            ShownControllerType = ControllerType;
            foreach (EHReplayKeyIcon KeyIcon in KeyIcons) KeyIcon.SetControllerType(ControllerType);
        }

        // Until someone presses a button, show the buttons of whoever started the replay
        private static InputDevice GetStartingDevice()
        {
            InputDevice Device = EHGameInstance.Instance.Player1InputDevice;
            if (Device != null) return Device;
            if (Gamepad.current != null) return Gamepad.current;
            return Keyboard.current;
        }
    }
}
