using System.Collections;
using System.Collections.Generic;
using UnityEngine;



public class EHGawrGura : EHPlayableCharacter
{
    public EHGuraTrident GuraTrident { get; set; }
    [SerializeField]
    private EHTridentHoldEffect GuraTridentHoldEffect;

    protected override void Awake()
    {
        base.Awake();
        CharacterInputComponent.OnButtonInputPressed += OnButtonInputPressed;
    }

    private void OnButtonInputPressed(EHBaseController.EButtonInput ButtonInput, bool PressedEvent)
    {
        if (!PressedEvent) return;
        
        switch (ButtonInput)
        {
            case EHBaseController.EButtonInput.Special:
                if (GuraTrident)
                {
                    GuraTrident.RedirectTrident();
                }
                return;
        }
    }

    public void OnTridentAttackStart()
    {
        EHTridentHoldEffect TridentHoldEffect = Instantiate(GuraTridentHoldEffect);
        EffectManagerComponent.ApplyEffect(TridentHoldEffect);
    }
}
