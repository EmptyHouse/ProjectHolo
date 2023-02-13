using System.Collections;
using System.Collections.Generic;
using UnityEngine;



public class EHGawrGura : EHPlayableCharacter
{
    public EHGuraTrident GuraTrident { get; set; }

    protected override void Awake()
    {
        base.Awake();
        CharacterInputComponent.OnButtonInputPressed += OnButtonInputPressed;
    }

    private void OnButtonInputPressed(EHBaseController.EButtonInput ButtonInput)
    {
        switch (ButtonInput)
        {
            case EHBaseController.EButtonInput.Special:
                if (GuraTrident)
                {
                    GuraTrident.RedirectTrident();
                    EHDebugUI.Instance.PrintMessage("I Made It Here");
                }
                return;
        }
    }
}
