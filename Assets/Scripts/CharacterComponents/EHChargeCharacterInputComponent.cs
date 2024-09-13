using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHChargeCharacterInputComponent : EHCharacterInputComponent
{
    private static readonly int Anim_ChargeHorizontal = Animator.StringToHash("ChargeH");
    private static readonly int Anim_ChargeVertical = Animator.StringToHash("ChargeV");
    private static readonly int Anim_HCF = Animator.StringToHash("HCF");
    private const byte HalfCircleEvent = 8;

    private readonly EDirectionalInput[] Input_HalfCF =
    {
        EDirectionalInput.Back, EDirectionalInput.DownBack, EDirectionalInput.Down, EDirectionalInput.DownForward,
        EDirectionalInput.Forward
    };
    private readonly EDirectionalInput[] Input_HalfCFAlt =
    {
        EDirectionalInput.Back, EDirectionalInput.DownBack, EDirectionalInput.Down, EDirectionalInput.Forward
    };
    private readonly EDirectionalInput[] Input_HalfCFAlt2 =
    {
        EDirectionalInput.Back, EDirectionalInput.Down, EDirectionalInput.DownForward, EDirectionalInput.Forward
    };

    [SerializeField] private int RequiredChargeFrames = 60;
    [SerializeField] private int ChargeInputBuffer = 8;

    private int HorizontalChargeLastHoldFrame = 0;
    private int HorizontalChargeLastReleaseFrame = 0;
    private int VerticalChargeLastHoldFrame = 0;
    private int VerticalChargeLastReleaseFrame = 0;

    public override void OnPressedInputEvent(EHBaseController.EButtonInput DeltaButtonInput)
    {
        base.OnPressedInputEvent(DeltaButtonInput);
        if ((DeltaButtonInput & EHBaseController.EButtonInput.DirectionButtons) ==
            EHBaseController.EButtonInput.None) return;
        int CurrentFrame = EHGameInstance.Instance.GameState.CurrentFrame;
        EDirectionalInput Direction = ButtonInputToDirectionalInput(DeltaButtonInput);
        int DirectionId = (int) Direction;
        if (DirectionId <= 2)
        {
            VerticalChargeLastHoldFrame = VerticalChargeLastReleaseFrame < VerticalChargeLastHoldFrame ? VerticalChargeLastHoldFrame : CurrentFrame;
        }
        else if (DirectionId >= 6)
        {
            if (ValidateChargeInput(VerticalChargeLastHoldFrame, VerticalChargeLastReleaseFrame, CurrentFrame))
            {
                CachedAnimator.SetTrigger(Anim_ChargeVertical, BufferedInputFrames);
            }
        }

        if (DirectionId % 3 == 0)
        {
            HorizontalChargeLastHoldFrame = HorizontalChargeLastReleaseFrame < HorizontalChargeLastHoldFrame
                ? HorizontalChargeLastHoldFrame : CurrentFrame;

        }
        else if (DirectionId % 3 == 2)
        {
            if (ValidateChargeInput(HorizontalChargeLastHoldFrame, HorizontalChargeLastReleaseFrame, CurrentFrame))
            {
                CachedAnimator.SetTrigger(Anim_ChargeHorizontal, BufferedInputFrames);
            }
        }
    }

    public override void OnReleaseInputEvent(EHBaseController.EButtonInput DeltaButtonInput)
    {
        base.OnReleaseInputEvent(DeltaButtonInput);
        if ((DeltaButtonInput & EHBaseController.EButtonInput.DirectionButtons) ==
            EHBaseController.EButtonInput.None) return;
        int CurrentFrame = EHGameInstance.Instance.GameState.CurrentFrame;
        EDirectionalInput Direction = ButtonInputToDirectionalInput(DeltaButtonInput);
        int DirectionId = (int) Direction;
        if (DirectionId <= 2)
        {
            VerticalChargeLastReleaseFrame = VerticalChargeLastHoldFrame < VerticalChargeLastReleaseFrame
                ? VerticalChargeLastReleaseFrame
                : CurrentFrame;
        }

        if (DirectionId % 3 == 0)
        {
            HorizontalChargeLastReleaseFrame = HorizontalChargeLastHoldFrame < HorizontalChargeLastReleaseFrame
                ? HorizontalChargeLastReleaseFrame : CurrentFrame;
        }
    }

    protected override void GenerateDirectionalInputTree()
    {
        base.GenerateDirectionalInputTree();
        DirectionalInputTree.AddDirectionalCommand(HalfCircleEvent, Input_HalfCF);
        DirectionalInputTree.AddDirectionalCommand(HalfCircleEvent, Input_HalfCFAlt);
        DirectionalInputTree.AddDirectionalCommand(HalfCircleEvent, Input_HalfCFAlt2);
    }

    protected override bool PerformDirectionalInputEvent(byte DirectionalInputEvent)
    {
        if (base.PerformDirectionalInputEvent(DirectionalInputEvent))
            return true;
        if (DirectionalInputEvent == HalfCircleEvent)
        {
            CachedAnimator.SetTrigger(Anim_HCF, BufferedInputFrames);
            return true;
        }
        return false;
    }

    private bool ValidateChargeInput(int LastHeldFrame, int LastReleasedFrame, int CurrentFrame)
    {
        if (LastReleasedFrame - LastHeldFrame < RequiredChargeFrames) return false;
        if (CurrentFrame - LastReleasedFrame > ChargeInputBuffer) return false;
        return true;
    }
    
    public override void ResetCharacterInput()
    {
        HorizontalChargeLastHoldFrame = 0;
        HorizontalChargeLastReleaseFrame = 0;
        VerticalChargeLastHoldFrame = 0;
        VerticalChargeLastReleaseFrame = 0;
    }
}
