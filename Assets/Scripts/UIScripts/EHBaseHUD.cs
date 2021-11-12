using System.Collections;
using System.Collections.Generic;
using UnityEngine.Events;
using UnityEngine;

public class EHBaseHUD : MonoBehaviour, ITickable
{
    public EHUIController UIPlayerController;
    private List<ITickable> TickableUIComponents = new List<ITickable>();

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

    public virtual void InitializeHUD(GameConfig GameConfig)
    {

    }
}
