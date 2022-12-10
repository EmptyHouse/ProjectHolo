using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.Events;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.InputSystem.InputAction;

using EmptyHouseGames.ProjectHolo;

public class EHBaseHUD : MonoBehaviour
{

    #region const values
    private const float JoystickThreshold = .5f;
    private const float WaitTimeBeforeAutoScroll = .35f;
    private const float WaitTimeAutoScroll = .1f;

    private const string MoveActionName = "Move";
    private const string SubmitActionName = "Submit";
    private const string CancelActionName = "Cancel";

    #endregion const values

    public UnityAction OnSubmitPressed;
    public UnityAction OnCanceledPressed;
    public UnityAction<FVector2Int> OnDirectionalInput;

    // Controller variables
    public PlayerInput UIPlayerController;

    private InputAction MoveAction;
    private InputAction SubmitAction;
    private InputAction CancelAction;

    private FVector2Int CurrentDirectionalInput;
    private bool IsScrolling = false;

    public EHBaseScene InitialScene;
    // Scene our HUD UI is going to have to tick at the very end of a frame, we will instead have the HUD keep track of all tickable components
    private List<ITickable> TickableUIComponents = new List<ITickable>();
    private Stack<EHBaseScene> SceneStack = new Stack<EHBaseScene>();
    [SerializeField]
    private List<FSceneTableRow> ScenesTable = new List<FSceneTableRow>();

    public EHBaseScene ActiveScene
    {
        get
        {
            if (SceneStack.TryPeek(out EHBaseScene outScene))
            {
                return outScene;
            }

            return null;
        }
    }
    

    #region monobehaviour methods
    protected virtual void Awake()
    {
        foreach (MonoBehaviour Child in GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (Child is ITickable && Child != this)
            { 
                TickableUIComponents.Add((ITickable)Child);
            }
        }
        foreach (FSceneTableRow Row in ScenesTable)
        {
            Row.Scene.SetAssociatedHUD(this);
        }
        SetupUIController();
    }

    protected void OnDestroy()
    {
        UnbindUIController();
    }

    public virtual void TickHUD()
    {
        foreach (ITickable TickableChild in TickableUIComponents)
        {
            if (TickableChild.BaseBehaviour.gameObject.activeInHierarchy)
            {
                TickableChild.Tick();
            }
        }
    }
    #endregion monobehaviour methods

    public virtual void InitializeGameHUD(EHMatchConfig GameConfig)
    {
        if (!InitialScene) return;
        
        PushScene(InitialScene);
    }
    #region scene methods
    // Adds a scene to the stack
    public void PushScene(EHBaseScene Scene)
    {
        EHBaseScene PreviousScene = SceneStack.Count > 0 ? SceneStack.Peek() : null;
        if (PreviousScene != null && !Scene.IsPopupScene)
        {
            PreviousScene.OnHideScene();
        }
        Scene.OnShowScene();
        SceneStack.Push(Scene);
    }

    // Removes a scene from the stack
    public void PopScene(EHBaseScene Scene)
    {
        if (SceneStack.Contains(Scene))
        {
            Scene.gameObject.SetActive(false);
            SceneStack.Pop();
            if (SceneStack.TryPeek(out EHBaseScene outScene))
            {
                outScene.OnShowScene();
            }
        }
    }

    public void PushScene(string SceneName)
    {
        EHBaseScene Scene = FindSceneByName(SceneName);
        if (Scene == null)
        {
            Debug.LogWarning("Scene Name " + SceneName + " Could Not Be Found");
            return;
        }
        PushScene(Scene);
    }

    public void PopScene(string SceneName)
    {
        EHBaseScene Scene = FindSceneByName(SceneName);
        if (Scene == null)
        {
            Debug.LogWarning("Scene Name " + SceneName + " Could Not Be Found");
            return;
        }
        PopScene(Scene);
    }

    public EHBaseScene FindSceneByName(string SceneName)
    {
        foreach (FSceneTableRow Row in ScenesTable)
        {
            if (Row.Id == SceneName)
            {
                return Row.Scene;
            }
        }
        return null;
    }

    // Returns whether or not our scene is currently in our HUD Scene Stack
    public bool IsSceneInStack(EHBaseScene Scene)
    {
        return SceneStack.Contains(Scene);
    }

    public bool IsSceneInStack(string SceneName)
    {
        EHBaseScene Scene = FindSceneByName(SceneName);
        return IsSceneInStack(Scene);
    }
    #endregion scene methods

    protected virtual void SetupUIController()
    {
        if (UIPlayerController == null)
        {
            return;
        }

        if (!UIPlayerController.SwitchCurrentControlScheme(EHGameInstance.GetAllValidDevices()))
        {
            Debug.LogWarning("Error assigning controllers...");
        }
        MoveAction = UIPlayerController.actions[MoveActionName];
        MoveAction.performed += OnMoveAction;
        UIPlayerController.actions[SubmitActionName].started += OnSubmitAction;
        UIPlayerController.actions[CancelActionName].started += OnCancelAction;
    }

    protected virtual void UnbindUIController()
    {
        if (UIPlayerController == null) return;

        MoveAction.performed -= OnMoveAction;
        UIPlayerController.actions[SubmitActionName].started -= OnSubmitAction;
        UIPlayerController.actions[CancelActionName].started -= OnCancelAction;
    }

    private void OnMoveAction(CallbackContext Context)
    {
        if (IsScrolling) return;
        Vector2Int JoystickInput = GetAdjustedPlayerInput(Context.ReadValue<Vector2>());
        if (JoystickInput != Vector2Int.zero)
        {
            StartCoroutine(HoldDirection(JoystickInput));
        }
    }

    private void OnSubmitAction(CallbackContext Context)
    {
        if (Context.ReadValueAsButton())
        {
            OnSubmitPressed?.Invoke();
            ActiveScene?.SubmitPressed();
        }
    }

    private void OnCancelAction(CallbackContext Context)
    {
        if (Context.ReadValueAsButton())
        {
            OnCanceledPressed?.Invoke();
            ActiveScene?.OnBackButtonPressed();
        }
    }

    // Coroutine to hold our directional input for scroling through options
    private IEnumerator HoldDirection(Vector2Int OriginalDirection)
    {
        if (IsScrolling) yield break;
        OnDirectionalInput?.Invoke(OriginalDirection);
        ActiveScene?.OnDirectionalInput(OriginalDirection);
        IsScrolling = true;
        float TimeRemaining = WaitTimeBeforeAutoScroll;
        Vector2Int JoystickDirection;
        while (TimeRemaining > 0)

        {
            yield return null;
            JoystickDirection = GetAdjustedPlayerInput(MoveAction.ReadValue<Vector2>());
            if (JoystickDirection != OriginalDirection)
            {
                IsScrolling = false;
                yield break;
            }
        }
        OnDirectionalInput?.Invoke(OriginalDirection);
        ActiveScene?.OnDirectionalInput(OriginalDirection);
        TimeRemaining = WaitTimeAutoScroll;
        do
        {
            yield return null;
            JoystickDirection = GetAdjustedPlayerInput(MoveAction.ReadValue<Vector2>());
            if (TimeRemaining <= 0)
            {
                OnDirectionalInput?.Invoke(OriginalDirection);
                TimeRemaining += WaitTimeAutoScroll;
            }
        }
        while (JoystickDirection == OriginalDirection) ;
        IsScrolling = false;
    }

    private Vector2Int GetAdjustedPlayerInput(Vector2 RawInput)
    {
        int X = Mathf.Abs(RawInput.x) > JoystickThreshold ? 1 : 0;
        int Y = Mathf.Abs(RawInput.y) > JoystickThreshold ? 1 : 0;
        return new Vector2Int(X * (int)Mathf.Sign(RawInput.x), -Y * (int)Mathf.Sign(RawInput.y));
    }
}

[System.Serializable]
public struct FSceneTableRow
{
    public string Id;
    public EHBaseScene Scene;
}
