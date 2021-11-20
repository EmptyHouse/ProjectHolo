using System.Collections;
using System.Collections.Generic;
using UnityEngine.Events;
using UnityEngine;

public class EHBaseHUD : MonoBehaviour, ITickable
{
    public EHUIController UIPlayerController;
    private List<ITickable> TickableUIComponents = new List<ITickable>();
    private Stack<EHBaseScene> SceneStack = new Stack<EHBaseScene>();

    #region monobehaviour methods
    protected virtual void Awake()
    {
        foreach (MonoBehaviour Child in GetComponentsInChildren<MonoBehaviour>())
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
            TickableChild.Tick();
        }
    }
    #endregion monobehaviour methods

    public virtual void InitializeHUD(EHGameConfig GameConfig)
    {

    }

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

    public void PopScene(EHBaseScene Scene)
    {
        if (SceneStack.Contains(Scene))
        {
            SceneStack.Pop();
            Scene.OnHideSceneEvent.Invoke();
        }
    }
}
