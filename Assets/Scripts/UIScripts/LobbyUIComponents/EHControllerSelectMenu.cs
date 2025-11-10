using System.Collections;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo.Managers;
using UnityEngine;
using UnityEngine.InputSystem;

using EmptyHouseGames.ProjectHolo.UI.HUD;

namespace EmptyHouseGames.ProjectHolo.UI.Lobby
{
    public class EHControllerSelectMenu : EHBaseScene
    {
        private class EHInputDeviceInfo
        {
            public FVector2Int PreviousInput;
            public InputDevice Device;
        }
        private const float ControllerDeadzone = .6f;
        [SerializeField]
        private EHControllerIcon ControllerTemplate;

        [SerializeField] 
        private List<EHControllerPlayerPanel> PlayerPanels;
        [SerializeField]
        private RectTransform ControllerStartingPivot;
        [SerializeField] 
        private SceneField CharacterSelectSceneToLoad;
        [SerializeField] 
        private EHFadeInUI fadeInUI;
        private List<EHControllerIcon> AllControllerIcons = new List<EHControllerIcon>();
    
        private List<EHInputDeviceInfo> AllAvailableControllers;
        private InputDevice Player1Device;
        private InputDevice Player2Device;
        private PlayerInput AllPlayerInput;

        private bool IsTransitioning;
    


        protected override void Awake()
        {
            base.Awake();
            AllAvailableControllers = new List<EHInputDeviceInfo>();
            AllPlayerInput = GetComponent<PlayerInput>();
        }

        public override void OnShowScene()
        {
            base.OnShowScene();
            InitializeControllers();
            InputAction MoveAction = AllPlayerInput.actions["Move"];
            MoveAction.performed += OnMoveController;
            MoveAction.canceled += OnMoveController;
        }

        public override void OnHideScene()
        {
            base.OnHideScene();
            InputAction MoveAction = AllPlayerInput.actions["Move"];
            MoveAction.performed -= OnMoveController;
            MoveAction.canceled += OnMoveController;
        }

        private void OnMoveController(InputAction.CallbackContext Context)
        {
            if (IsTransitioning) return;
        
            Vector2 Direction = Context.ReadValue<Vector2>();
            FVector2Int CurrentDirection = new FVector2Int((int)Mathf.Sign(Direction.x), 0);
            for (int i = 0; i < AllAvailableControllers.Count; ++i)
            {
                if (Context.control.device == AllAvailableControllers[i].Device)
                {
                    if (Mathf.Abs(Direction.x) < ControllerDeadzone)
                    {
                        AllAvailableControllers[i].PreviousInput = FVector2Int.Zero;
                        return;
                    }
                    if (Direction.x < 0 && CurrentDirection.X != AllAvailableControllers[i].PreviousInput.X)
                    {
                        if (Context.control.device == Player2Device)
                        {
                            SetPlayerUnoccupied(1, i);
                            Player2Device = null;
                        }
                        else if (Player1Device == null)
                        {
                            Player1Device = Context.control.device;
                            SetPlayerOccupied(0, i);
                        }
                    }
                    else
                    {
                        if (Direction.x > 0 && CurrentDirection.X != AllAvailableControllers[i].PreviousInput.X)
                        {
                            if (Context.control.device == Player1Device)
                            {
                                SetPlayerUnoccupied(0, i);
                                Player1Device = null;
                            }
                            else if (Player2Device == null)
                            {
                                Player2Device = Context.control.device;
                                SetPlayerOccupied(1, i);
                            }
                        }
                    }
                    AllAvailableControllers[i].PreviousInput = CurrentDirection;
                    return;
                }
            }
        }

        private void InitializeControllers()
        {
            Player1Device = null;
            Player2Device = null;
        
            foreach (EHControllerIcon ControllerIcon in AllControllerIcons)
            {
                Destroy(ControllerIcon.gameObject);
            }

            foreach (EHControllerPlayerPanel PlayerPanel in PlayerPanels)
            {
                PlayerPanel.SetIsOccupied(false);
            }
        
            AllAvailableControllers.Clear();
            AllControllerIcons.Clear();
        
            int index = 0;
            foreach (InputDevice PadDevice in Gamepad.all)
            {
                AllAvailableControllers.Add(new EHInputDeviceInfo()
                {
                    PreviousInput = FVector2Int.Zero,
                    Device = PadDevice
                });
            }
            if (Keyboard.current != null)
            {
                AllAvailableControllers.Add(new EHInputDeviceInfo()
                {
                    PreviousInput = FVector2Int.Zero,
                    Device = Keyboard.current,
                });
            }

            List<InputDevice> AllInputDevices = new List<InputDevice>();
            foreach (EHInputDeviceInfo DeviceInfo in AllAvailableControllers) AllInputDevices.Add(DeviceInfo.Device);
            AllPlayerInput.SwitchCurrentControlScheme(AllInputDevices.ToArray());
            foreach (EHInputDeviceInfo Device in AllAvailableControllers)
            {
                EHControllerIcon Controller = Instantiate(ControllerTemplate, this.transform);
                Controller.SetControllerNumber(index + 1);
                Controller.GetComponent<RectTransform>().anchoredPosition = (ControllerStartingPivot.anchoredPosition + (index++ * 25 * Vector2.down));
                AllControllerIcons.Add(Controller);
            }
        }
    
        private void SetPlayerOccupied(int PlayerIndex, int ControllerIndex)
        {
            PlayerPanels[PlayerIndex].SetIsOccupied(true);
            AllControllerIcons[ControllerIndex].SetSelectedPlayerNumber(PlayerIndex + 1);
            AllControllerIcons[ControllerIndex].MoveToPosition(PlayerPanels[PlayerIndex].GetControllerPosition());
            AssociatedHUD.PlayAudio(EHBaseHUD.EAudioType.Move);
        }

        private void SetPlayerUnoccupied(int PlayerIndex, int ControllerIndex)
        {
            PlayerPanels[PlayerIndex].SetIsOccupied(false);
            AllControllerIcons[ControllerIndex].SetSelectedPlayerNumber(0);
            AllControllerIcons[ControllerIndex].MoveToPosition(ControllerStartingPivot.anchoredPosition + (ControllerIndex * 25 * Vector2.down));
            AssociatedHUD.PlayAudio(EHBaseHUD.EAudioType.Move);
        }

        public override void OnBackButtonPressed(bool IsDown, int Index)
        {
            if (IsTransitioning) return;
        
            base.OnBackButtonPressed(IsDown, Index);
            if (IsDown)
            {
                PopMe();
                AssociatedHUD.PlayAudio(EHBaseHUD.EAudioType.Cancel);
            }
        }

        public override void OnSubmitButtonPressed(bool IsDown, int Index)
        {
            base.OnSubmitButtonPressed(IsDown, Index);
            if (!IsDown || IsTransitioning) return;
        
            if (Player1Device == null && Player2Device == null)
            {
                return;
            }

            StartCoroutine(BeginTransitionToCharacterSelect());
        }

        private IEnumerator BeginTransitionToCharacterSelect()
        {
            AssociatedHUD.PlayAudio(EHBaseHUD.EAudioType.Submit);
            IsTransitioning = true;
            EHGameInstance.Instance.Player1InputDevice = Player1Device;
            EHGameInstance.Instance.Player2InputDevice = Player2Device;
            fadeInUI.FadeIn(.5f);
            yield return new WaitForSeconds(.5f);
        
            EHGameInstance.Instance.LoadLevel(CharacterSelectSceneToLoad);
        }
    }
}