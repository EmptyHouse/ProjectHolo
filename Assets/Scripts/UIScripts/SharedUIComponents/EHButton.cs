using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class EHButton : EHSelectableUI
{
    [SerializeField]
    private string ButtonText = "Button";
    [Tooltip("Events that will be invoked after clicking the button")]
    public UnityEvent OnButtonPressedEvent;
    [SerializeField]
    private Image UI_ButtonImage;
    [SerializeField]
    private Text UI_ButtonText;
    
    [Header("Button Visuals")]
    public Color DefaultColor = Color.white;
    public Color SelectedColor = Color.white;
    public Color PressedColor = Color.gray;
    private bool ButtonHeld = false;
    

    #region monobehaviour methods
    protected override void OnValidate()
    {
        SetButtonText(ButtonText);
        if (UI_ButtonImage)
        {
            UI_ButtonImage.color = DefaultColor;
        }
        base.OnValidate();
    }
    #endregion monobehaviour methods
    public void SetButtonText(string ButtonText)
    {
        if (UI_ButtonText)
        {
            this.ButtonText = ButtonText;
            UI_ButtonText.text = ButtonText;
        }
    }

    public override void OnSelected()
    {
        ButtonHeld = false;
        if (UI_ButtonImage)
        {
            UI_ButtonImage.color = SelectedColor;
        }
    }

    public override void OnDeselected()
    {
        ButtonHeld = false;
        if (UI_ButtonImage)
        {
            UI_ButtonImage.color = DefaultColor;
        }
    }

    public override void OnPressed()
    {
        OnButtonPressedEvent?.Invoke();
        Debug.Log("Button: " + name + " was pressed");
    }

    public override void SetDisabled(bool IsDisabled)
    {
        base.SetDisabled(IsDisabled);
        if (UI_ButtonImage)
        {
            UI_ButtonImage.color = IsDisabled ? DisabledColor : DefaultColor;
        }
    }
}
