using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public abstract class EHSelectableUI : MonoBehaviour
{
    [SerializeField]
    protected bool IsDisabled = false;
    protected Color DisabledColor = Color.grey;

    #region monobehaviour methods
    protected virtual void OnValidate()
    {
        SetDisabled(IsDisabled);
    }
    #endregion monobehaviour methods

    public abstract void OnSelected();
    public abstract void OnDeselected();
    public abstract void OnPressed();

    public virtual void OnHorizontalDirectionChanged(int XInput)
    {
    }

    public virtual void SetDisabled(bool IsDisabled)
    {
        this.IsDisabled = IsDisabled;
    }

    public bool GetIsDisabled() => IsDisabled;
}
