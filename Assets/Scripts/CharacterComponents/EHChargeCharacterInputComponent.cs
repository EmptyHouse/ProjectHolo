using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHChargeCharacterInputComponent : EHCharacterInputComponent
{
    private static readonly int Anim_ChargeHorizontal = Animator.StringToHash("ChargeH");
    private static readonly int Anim_ChargeVertical = Animator.StringToHash("ChargeV");

    private int HorizontalChargeHoldTime = 0;
    private int VerticalChargeHold = 0;

    public override void OnPressedInputEvent(EHBaseController.EButtonInput DeltaButtonInput)
    {
        base.OnPressedInputEvent(DeltaButtonInput);
        
    }

    public override void OnReleaseInputEvent(EHBaseController.EButtonInput DeltaButtonInput)
    {
        base.OnReleaseInputEvent(DeltaButtonInput);
        
    }
}
