using System.Collections;
using System.Collections.Generic;
using UnityEngine.Events;
using UnityEngine;

public class EHBaseHUD : MonoBehaviour
{
    public EHUIController UIPlayerController;
    public EHBaseScene InitialScene;
    // Scene our HUD UI is going to have to tick at the very end of a frame, we will instead have the HUD keep track of all tickable components
    private List<ITickable> TickableUIComponents = new List<ITickable>();
    private Stack<EHBaseScene> SceneStack = new Stack<EHBaseScene>();
    [SerializeField]
    private List<FSceneTableRow> ScenesTable = new List<FSceneTableRow>();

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
    }

    public virtual void Tick()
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

    public virtual void InitializeHUD(EHGameConfig GameConfig)
    {

    }

    // Adds a scene to the stack
    public void PushScene(EHBaseScene Scene)
    {
        EHBaseScene PreviousScene = SceneStack.Peek();
        if (PreviousScene != null)
        {
            PreviousScene.OnHideSceneEvent?.Invoke();
        }
        SceneStack.Push(Scene);
        Scene.OnShowSceneEvent?.Invoke();
    }

    // Removes a scene from the stack
    public void PopScene(EHBaseScene Scene)
    {
        if (SceneStack.Contains(Scene))
        {
            SceneStack.Pop();
            Scene.OnHideSceneEvent?.Invoke();
        }
    }

    // Returns whether or not our scene is currently in our HUD Scene Stack
    public bool IsSceneInStack(EHBaseScene Scene)
    {
        return SceneStack.Contains(Scene);
    }
}

[System.Serializable]
public struct FSceneTableRow
{
    public string Id;
    public EHBaseScene Scene;
}
