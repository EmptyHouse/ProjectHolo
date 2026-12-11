using EmptyHouseGames.ProjectHolo.Controllers;
using EmptyHouseGames.ProjectHolo.Managers;
using UnityEngine;
using EmptyHouseGames.ProjectHolo.Network;

namespace EmptyHouseGames.ProjectHolo.CharacterComponent
{
    public class EHChargeCharacterInputComponent : EHCharacterInputComponent, ISerializable
    {
        private class ChargeInputStateHolder : CharacterInputStateHolder
        {
            public int HorizontalChargeLastHoldFrame = 0;
            public int HorizontalChargeLastReleaseFrame = 0;
            public int VerticalChargeLastHoldFrame = 0;
            public int VerticalChargeLastReleaseFrame = 0;
        }
    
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

        private ChargeInputStateHolder chargeStateHolder;
        #region replicated values

        private int r_HorizontalChargeLastHoldFrame
        {
            get => chargeStateHolder.HorizontalChargeLastHoldFrame;
            set => chargeStateHolder.HorizontalChargeLastHoldFrame = value;
        }

        private int r_HorizontalChargeLastReleaseFrame
        {
            get => chargeStateHolder.HorizontalChargeLastReleaseFrame;
            set => chargeStateHolder.HorizontalChargeLastReleaseFrame = value;
        }

        private int r_VerticalChargeLastHoldFrame
        {
            get => chargeStateHolder.VerticalChargeLastHoldFrame;
            set => chargeStateHolder.VerticalChargeLastHoldFrame = value;
        }

        private int r_VerticalChargeLastReleaseFrame
        {
            get => chargeStateHolder.VerticalChargeLastReleaseFrame;
            set => chargeStateHolder.VerticalChargeLastReleaseFrame = value;
        }
        #endregion
    
        #region monobehaviour methods

        protected override void Awake()
        {
            base.Awake();
            chargeStateHolder = characterInputStateHolder as ChargeInputStateHolder;
        }

        protected override CharacterInputStateHolder InitializeInputStateHolder()
        {
            return new ChargeInputStateHolder();
        }

        #endregion

        public override void OnPressedInputEvent(EHBaseController.EButtonInput DeltaButtonInput)
        {
            base.OnPressedInputEvent(DeltaButtonInput);
            if ((DeltaButtonInput & EHBaseController.EButtonInput.DirectionButtons) ==
                EHBaseController.EButtonInput.None) return;
            int CurrentFrame = EHGameInstance.Instance.GameState.r_CurrentFrame;
            EDirectionalInput Direction = ButtonInputToDirectionalInput(DeltaButtonInput);
            int DirectionId = (int) Direction;
            if (DirectionId <= 2)
            {
                r_VerticalChargeLastHoldFrame = r_VerticalChargeLastReleaseFrame < r_VerticalChargeLastHoldFrame ? r_VerticalChargeLastHoldFrame : CurrentFrame;
            }
            else if (DirectionId >= 6)
            {
                if (ValidateChargeInput(r_VerticalChargeLastHoldFrame, r_VerticalChargeLastReleaseFrame, CurrentFrame))
                {
                    CachedAnimator.SetTrigger(Anim_ChargeVertical, BufferedInputFrames);
                }
            }

            if (DirectionId % 3 == 0)
            {
                r_HorizontalChargeLastHoldFrame = r_HorizontalChargeLastReleaseFrame < r_HorizontalChargeLastHoldFrame
                    ? r_HorizontalChargeLastHoldFrame : CurrentFrame;

            }
            else if (DirectionId % 3 == 2)
            {
                if (ValidateChargeInput(r_HorizontalChargeLastHoldFrame, r_HorizontalChargeLastReleaseFrame, CurrentFrame))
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
            int CurrentFrame = EHGameInstance.Instance.GameState.r_CurrentFrame;
            EDirectionalInput Direction = ButtonInputToDirectionalInput(DeltaButtonInput);
            int DirectionId = (int) Direction;
            if (DirectionId <= 2)
            {
                r_VerticalChargeLastReleaseFrame = r_VerticalChargeLastHoldFrame < r_VerticalChargeLastReleaseFrame
                    ? r_VerticalChargeLastReleaseFrame
                    : CurrentFrame;
            }

            if (DirectionId % 3 == 0)
            {
                r_HorizontalChargeLastReleaseFrame = r_HorizontalChargeLastHoldFrame < r_HorizontalChargeLastReleaseFrame
                    ? r_HorizontalChargeLastReleaseFrame : CurrentFrame;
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
            r_HorizontalChargeLastHoldFrame = 0;
            r_HorizontalChargeLastReleaseFrame = 0;
            r_VerticalChargeLastHoldFrame = 0;
            r_VerticalChargeLastReleaseFrame = 0;
        }
    
        #region serialize functions

        public override void WriteState(EHStateWriter Writer)
        {
            base.WriteState(Writer);
            Writer.Write(chargeStateHolder.HorizontalChargeLastHoldFrame, "HorizontalChargeLastHoldFrame");
            Writer.Write(chargeStateHolder.HorizontalChargeLastReleaseFrame, "HorizontalChargeLastReleaseFrame");
            Writer.Write(chargeStateHolder.VerticalChargeLastHoldFrame, "VerticalChargeLastHoldFrame");
            Writer.Write(chargeStateHolder.VerticalChargeLastReleaseFrame, "VerticalChargeLastReleaseFrame");
        }

        public override void ReadState(EHStateReader Reader)
        {
            base.ReadState(Reader);
            chargeStateHolder.HorizontalChargeLastHoldFrame = Reader.ReadInt();
            chargeStateHolder.HorizontalChargeLastReleaseFrame = Reader.ReadInt();
            chargeStateHolder.VerticalChargeLastHoldFrame = Reader.ReadInt();
            chargeStateHolder.VerticalChargeLastReleaseFrame = Reader.ReadInt();
        }

        // Legacy holder path. Not used while UsesBinaryState is true; removed when the migration is finished
        public override void LoadStateHolder(EHStateHolder ReloadState)
        {
            base.LoadStateHolder(ReloadState);
            chargeStateHolder = ReloadState as ChargeInputStateHolder;
        }
        #endregion
    }
}