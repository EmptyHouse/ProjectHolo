using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using TMPro;

public class EHButton : EHSelectableUI
{
    
    [SerializeField]
    private string ButtonText = "Button";
    [Tooltip("Events that will be invoked after clicking the button")]
    public UnityEvent OnButtonPressedEvent;

    public UnityEvent OnButtonSelected;
    public UnityEvent OnButtonDeselected;
    
    [SerializeField]
    protected Image UI_ButtonImage;
    [SerializeField] 
    protected Image UI_ButtonFrame;
    [SerializeField]
    protected TMP_Text UI_ButtonText;
    
    [Header("Button Visuals")]
    public Color DefaultColor = Color.white;
    public Color SelectedColor = Color.white;
    public Color PressedColor = Color.gray;
    [SerializeField] 
    private Sprite SelectedFrame;
    [SerializeField] 
    private Sprite DeselectedFrame;
    
    public bool IsSelected { get; private set; }
    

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
        if (UI_ButtonImage)
        {
            UI_ButtonImage.color = SelectedColor;
        }

        if (UI_ButtonFrame && SelectedFrame)
        {
            UI_ButtonFrame.sprite = SelectedFrame;
        }

        if (!IsSelected)
        {
            IsSelected = true;
            OnButtonSelected?.Invoke();;
        }
    }

    public override void OnDeselected()
    {
        if (UI_ButtonImage)
        {
            UI_ButtonImage.color = DefaultColor;
        }

        if (UI_ButtonFrame && DeselectedFrame)
        {
            UI_ButtonFrame.sprite = DeselectedFrame;
        }

        if (IsSelected)
        {
            IsSelected = false;
            OnButtonDeselected?.Invoke();
        }
    }

    public override void OnPressed()
    {
        OnButtonPressedEvent?.Invoke();
        EHGameInstance.Instance.GameHUD.PlayAudio(EHBaseHUD.EAudioType.Submit);
        // Debug.Log("Button: " + name + " was pressed");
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
