using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using EmptyHouseGames.ProjectHolo;

public class EHBaseScene : MonoBehaviour
{
    [SerializeField]
    [Tooltip("Mark this true if this is a scene that will act as a popup instead of an entirely different window")]
    private bool isPopupScene = false;

    protected EHBaseHUD AssociatedHUD;
    [SerializeField]
    protected List<EHSelectableUI> SelectableUIList;
    protected int CurrentSelectableIndex = -1;
    public bool IsPopupScene { get { return isPopupScene; } }

    #region monobehaviour methods
    protected virtual void Awake()
    {
        AssociatedHUD = GetComponentInParent<EHBaseHUD>();
        DeselectAllElements();
    }
    #endregion monobehaviour methods

    public void SetAssociatedHUD(EHBaseHUD AssociatedHUD)
    {
        this.AssociatedHUD = AssociatedHUD;
    }

    protected void DeselectAllSelectableUI(List<EHSelectableUI> SelectableUIList)
    {
        foreach (EHSelectableUI SelectableUI in SelectableUIList)
        {
            SelectableUI.OnDeselected();
        }
    }

    #region scene methods
    public virtual void OnShowScene()
    {
        this.gameObject.SetActive(true);
        if (CurrentSelectableIndex < 0 && SelectableUIList.Count > 0)
        {
            CurrentSelectableIndex = 0;
        }
        SelectUIElement(CurrentSelectableIndex, true);
    }

    public virtual void OnHideScene()
    {
        this.gameObject.SetActive(false);
    }

    public virtual void PushMe()
    {
        AssociatedHUD.PushScene(this);
        SelectUIElement(0);
    }

    public virtual void PopMe()
    {
        AssociatedHUD.PopScene(this);
        CurrentSelectableIndex = -1;
    }

    protected bool IsOnStack()
    {
        return AssociatedHUD.IsSceneInStack(this);
    }
    #endregion scene methods
    protected virtual void SelectUIElement(int SelectableIndex, bool ForceSelect = false)
    {
        if (SelectableUIList.Count == 0) return;
        int AdjustedIndex = (SelectableIndex + SelectableUIList.Count) % SelectableUIList.Count;
        if (AdjustedIndex != CurrentSelectableIndex || ForceSelect)
        {
            if (CurrentSelectableIndex >= 0)
            {
                SelectableUIList[CurrentSelectableIndex].OnDeselected();
            }
            CurrentSelectableIndex = AdjustedIndex;
            SelectableUIList[CurrentSelectableIndex].OnSelected();
        }
    }

    protected void DeselectAllElements()
    {
        foreach (EHSelectableUI SelectableUI in SelectableUIList)
        {
            SelectableUI.OnDeselected();
        }
    }

    public virtual void SubmitPressed()
    {
        if (CurrentSelectableIndex >= 0)
        {
            SelectableUIList[CurrentSelectableIndex].OnPressed();
        }
    }

    public void OnDirectionalInput(FVector2Int InputDirection)
    {
        SelectUIElement(CurrentSelectableIndex + InputDirection.Y);
    }

    public virtual void OnBackButtonPressed()
    {
        
    }
}
