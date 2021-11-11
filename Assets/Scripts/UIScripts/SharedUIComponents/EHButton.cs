using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class EHButton : EHSelectableUI
{
    [SerializeField]
    private string ButtonText;
    [Tooltip("Events that will be invoked after clicking the button")]
    public UnityEvent OnButtonPressedEvent;
    [SerializeField]
    private Image UI_ButtonImage;
    [SerializeField]
    private Text UI_ButtonText;

    #region monobehaviour methods
    private void OnValidate()
    {
        //SetButtonText(ButtonText);
    }
    #endregion monobehaviour methods
    public void SetButtonText(string ButtonText)
    {
        this.ButtonText = ButtonText;
        UI_ButtonText.text = ButtonText;
    }

    public override void OnSelected()
    {

    }

    public override void OnDeselected()
    {

    }

    public virtual void ButtonPressed()
    {
        OnButtonPressedEvent.Invoke();
    }
}
