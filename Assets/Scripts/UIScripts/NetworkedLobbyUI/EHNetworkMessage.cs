using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class EHNetworkMessage : EHBaseScene
{
    [SerializeField] private EHLocalizedTextComponent MessageText;
    [SerializeField] private bool CanBeBackedOut;

    public void ShowMessage(FText TextToDisplay)
    {
        PushMe();
        MessageText.SetText(TextToDisplay);
    }

    public void HideMessage()
    {
        PopMe();
    }

    public override void OnBackButtonPressed(bool IsDown, int Index)
    {
        base.OnBackButtonPressed(IsDown, Index);
        if (CanBeBackedOut)
        {
            PopMe();
        }
    }
}
