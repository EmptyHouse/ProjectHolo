using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class EHBaseScene : MonoBehaviour
{
    public UnityEvent OnShowSceneEvent;
    public UnityEvent OnHideSceneEvent;

    private EHBaseHUD AssociatedHUD;
    private EHSelectableUI InitialSelectableUI;

    #region scene methods
    public virtual void ShowScene()
    {
        this.gameObject.SetActive(true);
        OnShowSceneEvent?.Invoke();
    }

    public virtual void HideScene()
    {
        this.gameObject.SetActive(false);
        OnHideSceneEvent?.Invoke();
    }

    public virtual void PushMe()
    {
        AssociatedHUD.PushScene(this);
    }

    public virtual void PopMe()
    {
        AssociatedHUD.PopScene(this);
    }

    protected bool IsOnStack()
    {
        return AssociatedHUD.IsSceneInStack(this);
    }
    #endregion scene methods
}
