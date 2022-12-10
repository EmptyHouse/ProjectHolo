using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class EHControllerSelectMenu : EHBaseScene
{
    private const float ControllerDeadzone = .6f;
    [SerializeField]
    private EHControllerIcon ControllerTemplate;

    [SerializeField] 
    private List<EHControllerPlayerPanel> PlayerPanels;
    [SerializeField]
    private RectTransform ControllerStartingPivot;
    [SerializeField] 
    private SceneField CharacterSelectSceneToLoad;
    private List<EHControllerIcon> AllControllerIcons = new List<EHControllerIcon>();
    
    private List<InputDevice> AllAvailableControllers;
    private InputDevice Player1Device;
    private InputDevice Player2Device;
    private PlayerInput AllPlayerInput;


    protected override void Awake()
    {
        base.Awake();
        AllAvailableControllers = new List<InputDevice>();
        AllPlayerInput = GetComponent<PlayerInput>();
    }

    public override void OnShowScene()
    {
        base.OnShowScene();
        InitializeControllers();
        InputAction MoveAction = AllPlayerInput.actions["Move"];
        MoveAction.performed += OnMoveController;
    }

    public override void OnHideScene()
    {
        base.OnHideScene();
        InputAction MoveAction = AllPlayerInput.actions["Move"];
        MoveAction.performed -= OnMoveController;
    }

    private void OnMoveController(InputAction.CallbackContext Context)
    {
        Vector2 Direction = Context.ReadValue<Vector2>();
        if (Mathf.Abs(Direction.x) < ControllerDeadzone) return;
        for (int i = 0; i < AllAvailableControllers.Count; ++i)
        {
            if (Context.control.device == AllAvailableControllers[i])
            {
                if (Direction.x < 0)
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
            AllAvailableControllers.Add(PadDevice);
        }
        if (Keyboard.current != null)
        {
            AllAvailableControllers.Add(Keyboard.current);
        }

        AllPlayerInput.SwitchCurrentControlScheme(AllAvailableControllers.ToArray());
        foreach (InputDevice Device in AllAvailableControllers)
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
    }

    private void SetPlayerUnoccupied(int PlayerIndex, int ControllerIndex)
    {
        PlayerPanels[PlayerIndex].SetIsOccupied(false);
        AllControllerIcons[ControllerIndex].SetSelectedPlayerNumber(0);
        AllControllerIcons[ControllerIndex].MoveToPosition(ControllerStartingPivot.anchoredPosition + (ControllerIndex * 25 * Vector2.down));
    }

    public override void OnBackButtonPressed()
    {
        base.OnBackButtonPressed();
        PopMe();
    }

    public override void SubmitPressed()
    {
        base.SubmitPressed();
        
        EHGameInstance.Instance.Player1InputDevice = Player1Device;
        EHGameInstance.Instance.Player2InputDevice = Player2Device;
        
        EHGameInstance.Instance.LoadLevel(CharacterSelectSceneToLoad);
    }
}
