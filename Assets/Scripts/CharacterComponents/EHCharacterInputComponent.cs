using System.Collections.Generic;
using UnityEngine;
using EmptyHouseGames.ProjectHolo.Network;
using UnityEngine.Events;

using EmptyHouseGames.ProjectHolo.Animation;
using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.Controllers;
using EmptyHouseGames.ProjectHolo.Managers;

namespace EmptyHouseGames.ProjectHolo.CharacterComponent
{
    [RequireComponent(typeof(EHPlayableCharacter))]
    [RequireComponent(typeof(EHStateMachine))]
    public class EHCharacterInputComponent : EHCharacterComponent, ISerializable, IRollbackState
    {
        protected class CharacterInputStateHolder : EHStateHolder
        {
            public UnityAction<EHBaseController.EButtonInput, bool> OnButtonInputPressed;
        }
    
        private const EHBaseController.EButtonInput ValidateDirectionalInput = EHBaseController.EButtonInput.Up | EHBaseController.EButtonInput.Down | EHBaseController.EButtonInput.Left | EHBaseController.EButtonInput.Right;
        public const int BufferedInputFrames = 12;
        private const int GrabBufferInputFrames = 3;
        private const int DirectionalInputBuffer = 20;

        // Event values. May need to rethink how this works later.
        private const byte DoubleForwardEvent = 1;
        private const byte DoubleBackEvent = 2;
        private const byte DoubleDownEvent = 3;
        private const byte QuarterCircleForwardEvent = 4;
        private const byte QuarterCircleBackEvent = 5;
        private const byte DoubleQuarterCircleForwardEvent = 6;

        private static readonly int Anim_LightAttackPress = Animator.StringToHash("LightPress");
        private static readonly int Anim_LightAttack = Animator.StringToHash("Light");
        private static readonly int Anim_LightAttackRelease = Animator.StringToHash("LightRelease");
        private static readonly int Anim_MediumAttackPress = Animator.StringToHash("MediumPress");
        private static readonly int Anim_MediumAttack = Animator.StringToHash("Medium");
        private static readonly int Anim_MediumAttackRelease = Animator.StringToHash("MediumRelease");
        private static readonly int Anim_HeavyAttackPress = Animator.StringToHash("HeavyPress");
        private static readonly int Anim_HeavyAttack = Animator.StringToHash("Heavy");
        private static readonly int Anim_HeavyAttackRelease = Animator.StringToHash("HeavyRelease");
        private static readonly int Anim_SpecialAttackPress = Animator.StringToHash("SpecialPress");
        private static readonly int Anim_SpecialAttack = Animator.StringToHash("Special");
        private static readonly int Anim_SpecialAttackRelease = Animator.StringToHash("SpecialRelease");
        private static readonly int Anim_GrabInputPress = Animator.StringToHash("Grab");
        private static readonly int Anim_AnyAttack = Animator.StringToHash("AnyAttack");// Event used to indicate any attack has occurred. Should help with organization in our station machine
        private static readonly int Anim_QCF = Animator.StringToHash("QCF");// Quarter Circle Forward
        private static readonly int Anim_QCB = Animator.StringToHash("QCB");// Quarter Circle Back
        private static readonly int Anim_DoubleQCF = Animator.StringToHash("DoubleQCF");
        private static readonly int Anim_DoubleD = Animator.StringToHash("DoubleD");// Double Tap Down
        private static readonly int Anim_Burst = Animator.StringToHash("Burst");
        private static readonly int Anim_VerticalInput = Animator.StringToHash("VInput");
        private static readonly int Anim_HorizontalInput = Animator.StringToHash("HInput");


        #region const directional inputs
        private readonly EDirectionalInput[] Input_DoubleF = { EDirectionalInput.Neutral, EDirectionalInput.Forward, EDirectionalInput.Neutral, EDirectionalInput.Forward };
        private readonly EDirectionalInput[] Input_DoubleFAlt = {EDirectionalInput.Neutral, EDirectionalInput.UpForward, EDirectionalInput.Neutral, EDirectionalInput.Forward};
        private readonly EDirectionalInput[] Input_DoubleFAlt2 = {EDirectionalInput.Neutral, EDirectionalInput.UpForward, EDirectionalInput.Forward, EDirectionalInput.Neutral, EDirectionalInput.Forward};
        private readonly EDirectionalInput[] Input_DoubleB = { EDirectionalInput.Neutral, EDirectionalInput.Back, EDirectionalInput.Neutral, EDirectionalInput.Back };
        private readonly EDirectionalInput[] Input_DoubleBAlt = {EDirectionalInput.Neutral, EDirectionalInput.UpBack, EDirectionalInput.Neutral, EDirectionalInput.Back};
        private readonly EDirectionalInput[] Input_DoubleBAlt2 = {EDirectionalInput.Neutral, EDirectionalInput.UpBack, EDirectionalInput.Back, EDirectionalInput.Neutral, EDirectionalInput.Back};
        private readonly EDirectionalInput[] Input_DoubleD = { EDirectionalInput.Neutral, EDirectionalInput.Down, EDirectionalInput.Neutral, EDirectionalInput.Down };
        private readonly EDirectionalInput[] Input_QCF = { EDirectionalInput.Down, EDirectionalInput.DownForward, EDirectionalInput.Forward };
        private readonly EDirectionalInput[] Input_QCFAlt = {EDirectionalInput.Down, EDirectionalInput.Forward};
        private readonly EDirectionalInput[] Input_QCB = { EDirectionalInput.Down, EDirectionalInput.DownBack, EDirectionalInput.Back };
        private readonly EDirectionalInput[] Input_QCBAlt = { EDirectionalInput.Down, EDirectionalInput.Back };
        private readonly EDirectionalInput[] Input_DoubleQCF =
        {
            EDirectionalInput.Down, EDirectionalInput.DownForward, EDirectionalInput.Forward, EDirectionalInput.Neutral,
            EDirectionalInput.Down, EDirectionalInput.DownForward, EDirectionalInput.Forward
        };
        private readonly EDirectionalInput[] Input_DoubleQCFAlt =
        {
            EDirectionalInput.Down, EDirectionalInput.DownForward, EDirectionalInput.Forward,
            EDirectionalInput.Down, EDirectionalInput.DownForward, EDirectionalInput.Forward
        };
        private readonly EDirectionalInput[] Input_DoubleQCFAlt2 =
        {
            EDirectionalInput.Down, EDirectionalInput.DownForward, EDirectionalInput.Forward, EDirectionalInput.DownForward,
            EDirectionalInput.Down, EDirectionalInput.DownForward, EDirectionalInput.Forward
        };
        private const EHBaseController.EButtonInput DirectionalInputCheck = EHBaseController.EButtonInput.Down |
                                                                            EHBaseController.EButtonInput.Up |
                                                                            EHBaseController.EButtonInput.Right |
                                                                            EHBaseController.EButtonInput.Left;

        public const EHBaseController.EButtonInput AttackInputCheck = EHBaseController.EButtonInput.Light |
                                                                      EHBaseController.EButtonInput.Medium |
                                                                      EHBaseController.EButtonInput.Heavy |
                                                                      EHBaseController.EButtonInput.Special;
        #endregion const directional inputs

        protected enum EDirectionalInput : byte
        {
            DownBack = 0,
            Down = 1,
            DownForward = 2,
            Back = 3,
            Neutral = 4,
            Forward = 5,
            UpBack = 6,
            Up = 7,
            UpForward = 8,
            Size
        }

        public UnityAction<EHBaseController.EButtonInput, bool> OnButtonInputPressed;
        private EHBaseController CachedController;
        protected EHStateMachine CachedAnimator;
        protected InputTree DirectionalInputTree;

        protected CharacterInputStateHolder characterInputStateHolder;

        #region monobehaviour methods
        protected override void Awake()
        {
            base.Awake();
            GenerateDirectionalInputTree();
            characterInputStateHolder = InitializeInputStateHolder();
        }

        protected virtual CharacterInputStateHolder InitializeInputStateHolder()
        {
            return new CharacterInputStateHolder();
        }

        public void Start()
        {
            CachedController = AssociatedCharacter.CharacterController;
            CachedController.OnButtonPressedEvent += OnPressedInputEvent;
            CachedController.OnButtonReleasedEvent += OnReleaseInputEvent;
            CachedAnimator = AssociatedCharacter.ActorStateMachine;
        }
        #endregion monobehaviour methods

        public virtual void OnPressedInputEvent(EHBaseController.EButtonInput DeltaButtonInput)
        {
            UpdateDirectionalInput(DeltaButtonInput);
            if (UpdateButtonInputsForAnimator(DeltaButtonInput, true))
            {
                AssociatedActor.ActorStateMachine.SetTrigger(Anim_AnyAttack, BufferedInputFrames);
            }
            CheckForBurstInput(DeltaButtonInput);
        }
    
        public virtual void ResetCharacterInput()
        {
        }

        public virtual void OnReleaseInputEvent(EHBaseController.EButtonInput DeltaButtonInput)
        {
            UpdateDirectionalInput(DeltaButtonInput);
            UpdateButtonInputsForAnimator(DeltaButtonInput, false);
        }

        private void UpdateDirectionalInput(EHBaseController.EButtonInput DeltaButtonInput)
        {
            // Check that the button event was related to a directional input
            if ((DeltaButtonInput & ValidateDirectionalInput) == EHBaseController.EButtonInput.None)
            {
                return;
            }
            //Generate list of directional inputs and check against tree
            int CurrentFrame = EHGameInstance.Instance.GameState.r_CurrentFrame;
            EHBaseController.EButtonInput LastButtonInput = CachedController.GetButtonInputAtFrame(CurrentFrame) & ValidateDirectionalInput;
            EDirectionalInput LastDirectionalInput = ButtonInputToDirectionalInput(LastButtonInput);
            int ButtonInputValue = (int) LastDirectionalInput;
            CachedAnimator.SetInteger(Anim_VerticalInput, (ButtonInputValue / 3) - 1);
            CachedAnimator.SetInteger(Anim_HorizontalInput, (ButtonInputValue % 3) - 1);
            CheckDirectionalInputs(LastButtonInput, LastDirectionalInput);
        }

        private void CheckDirectionalInputs(EHBaseController.EButtonInput LastButtonInput, EDirectionalInput LastDirectionalInput)
        {
            int CurrentFrame = EHGameInstance.Instance.GameState.r_CurrentFrame;
            int EndSearchFrame = Mathf.Max(CurrentFrame - DirectionalInputBuffer, 0);
            List<EDirectionalInput> DirectionalInputList = new List<EDirectionalInput> {LastDirectionalInput};
            for (int i = CurrentFrame; i > EndSearchFrame; --i)
            {
                EHBaseController.EButtonInput CompareButtonInput = CachedController.GetButtonInputAtFrame(i) & ValidateDirectionalInput;
                if (CompareButtonInput != LastButtonInput)
                {
                    DirectionalInputList.Add(ButtonInputToDirectionalInput(CompareButtonInput));
                    LastButtonInput = CompareButtonInput;
                }
            }
            byte  DirectionInputEventId = DirectionalInputTree.ValidateDirectionalInput(DirectionalInputList);
            if (DirectionInputEventId != 0)
            {
                PerformDirectionalInputEvent(DirectionInputEventId);
            }
        }
    
        protected virtual bool PerformDirectionalInputEvent(byte DirectionalInputEvent)
        {
            switch (DirectionalInputEvent)
            {
                case DoubleForwardEvent:
                    AssociatedCharacter.MovementComponent.AttemptDash(false, BufferedInputFrames);
                    return true;
                case DoubleBackEvent:
                    AssociatedCharacter.MovementComponent.AttemptDash(true, BufferedInputFrames);
                    return true;
                case DoubleDownEvent:
                    CachedAnimator.SetTrigger(Anim_DoubleD, BufferedInputFrames);
                    return true;
                case QuarterCircleBackEvent:
                    CachedAnimator.SetTrigger(Anim_QCB, BufferedInputFrames);
                    return true;
                case QuarterCircleForwardEvent:
                    CachedAnimator.SetTrigger(Anim_QCF, BufferedInputFrames);
                    return true;
                case DoubleQuarterCircleForwardEvent:
                    CachedAnimator.SetTrigger(Anim_DoubleQCF, BufferedInputFrames);
                    return true;
            }
            return false;
        }

        protected EDirectionalInput ButtonInputToDirectionalInput(EHBaseController.EButtonInput ButtonInput)
        {
            int DirectionalInput = (int)EDirectionalInput.Neutral;
            DirectionalInput += ((EHBaseController.EButtonInput.Up & ButtonInput) != 0) ? 3 : 0;
            DirectionalInput -= ((EHBaseController.EButtonInput.Down & ButtonInput) != 0) ? 3 : 0;
            DirectionalInput += (((EHBaseController.EButtonInput.Right & ButtonInput) != 0) ? 1 : 0) * (int)Mathf.Sign(transform.localScale.x);
            DirectionalInput -= (((EHBaseController.EButtonInput.Left & ButtonInput) != 0) ? 1 : 0) * (int)Mathf.Sign(transform.localScale.x);
            return (EDirectionalInput)DirectionalInput;
        }

        public bool IsButtonHeld(EHBaseController.EButtonInput Input)
        {
            return CachedController.GetButtonHeld(Input);
        }
    
        private bool UpdateButtonInputsForAnimator(EHBaseController.EButtonInput ButtonInput, bool PressedEvent)
        {
            List<int> PressedTriggerHash = new List<int>(8);
            List<int> HeldButtonHash = new List<int>(8);
            if ((ButtonInput & EHBaseController.EButtonInput.Light) != EHBaseController.EButtonInput.None)
            {
                PressedTriggerHash.Add(PressedEvent ? Anim_LightAttackPress : Anim_LightAttackRelease);
                HeldButtonHash.Add(Anim_LightAttack);
                OnButtonInputPressed?.Invoke(EHBaseController.EButtonInput.Light, PressedEvent);
                OnLightButtonPressed();
            }
            if ((ButtonInput & EHBaseController.EButtonInput.Medium) != EHBaseController.EButtonInput.None)
            {
                PressedTriggerHash.Add(PressedEvent ? Anim_MediumAttackPress : Anim_MediumAttackRelease);
                HeldButtonHash.Add(Anim_MediumAttack);
                OnButtonInputPressed?.Invoke(EHBaseController.EButtonInput.Medium, PressedEvent);
                OnMediumButtonPressed();
            }
            if ((ButtonInput & EHBaseController.EButtonInput.Heavy) != EHBaseController.EButtonInput.None)
            {
                PressedTriggerHash.Add(PressedEvent ? Anim_HeavyAttackPress : Anim_HeavyAttackRelease);
                HeldButtonHash.Add(Anim_HeavyAttack);
                OnButtonInputPressed?.Invoke(EHBaseController.EButtonInput.Heavy, PressedEvent);
                OnHeavyButtonPressed();
            }
            if ((ButtonInput & EHBaseController.EButtonInput.Special) != EHBaseController.EButtonInput.None)
            {
                PressedTriggerHash.Add(PressedEvent ? Anim_SpecialAttackPress : Anim_SpecialAttackRelease);
                HeldButtonHash.Add(Anim_SpecialAttack);
                OnButtonInputPressed?.Invoke(EHBaseController.EButtonInput.Special, PressedEvent);
                OnSpecialButtonPressed();
            }

            foreach (int Hash in PressedTriggerHash)
            {
                AssociatedCharacter.ActorStateMachine.SetTrigger(Hash, BufferedInputFrames);
            }

            foreach (int Hash in HeldButtonHash)
            {
                AssociatedActor.ActorStateMachine.SetBool(Hash, PressedEvent);
            }
            return HeldButtonHash.Count > 0;
        }
    
        #region override button events

        private const int ComboButtonBuffer = 2;
        protected virtual void OnSpecialButtonPressed()
        {
            // Check for grab input
            if (CachedController.WasInputPressedWithinFrames(EHBaseController.EButtonInput.Light,
                    ComboButtonBuffer))
            {
                AssociatedActor.ActorStateMachine.SetTrigger(Anim_GrabInputPress, GrabBufferInputFrames);
            }
        }

        protected virtual void OnLightButtonPressed()
        {
            // Check for grab input
            if (CachedController.WasInputPressedWithinFrames(EHBaseController.EButtonInput.Special, 
                    ComboButtonBuffer))
            {
                AssociatedActor.ActorStateMachine.SetTrigger(Anim_GrabInputPress, BufferedInputFrames);
            }
        }

        protected virtual void OnMediumButtonPressed()
        {
            if (CachedController.WasInputPressedWithinFrames(EHBaseController.EButtonInput.Heavy,
                    ComboButtonBuffer))
            {
                int HorizontalAxis = CachedController.GetHorizontalAxis();
                bool IsFacingLeft = AssociatedCharacter.MovementComponent.r_IsFacingLeft;
                HorizontalAxis *= IsFacingLeft ? -1 : 1;
                AssociatedCharacter.MovementComponent.AttemptDash(HorizontalAxis < 0, BufferedInputFrames);
            }
        }

        protected virtual void OnHeavyButtonPressed()
        {
            if (CachedController.WasInputPressedWithinFrames(EHBaseController.EButtonInput.Medium, 
                    ComboButtonBuffer))
            {
                int HorizontalAxis = CachedController.GetHorizontalAxis();
                bool IsFacingLeft = AssociatedCharacter.MovementComponent.r_IsFacingLeft;
                HorizontalAxis *= IsFacingLeft ? -1 : 1;
                AssociatedCharacter.MovementComponent.AttemptDash(HorizontalAxis < 0, BufferedInputFrames);
            }
        }

        protected virtual void OnSpecialButtonReleased()
        {
        
        }

        #endregion override button events
    
        protected virtual void GenerateDirectionalInputTree()
        {
            DirectionalInputTree = new InputTree();
            DirectionalInputTree.AddDirectionalCommand(QuarterCircleForwardEvent, Input_QCF);
            DirectionalInputTree.AddDirectionalCommand(QuarterCircleForwardEvent, Input_QCFAlt);
            DirectionalInputTree.AddDirectionalCommand(QuarterCircleBackEvent, Input_QCB);
            DirectionalInputTree.AddDirectionalCommand(QuarterCircleBackEvent, Input_QCBAlt);
            DirectionalInputTree.AddDirectionalCommand(DoubleForwardEvent, Input_DoubleF);
            DirectionalInputTree.AddDirectionalCommand(DoubleForwardEvent, Input_DoubleFAlt);
            DirectionalInputTree.AddDirectionalCommand(DoubleForwardEvent, Input_DoubleFAlt2);
            DirectionalInputTree.AddDirectionalCommand(DoubleBackEvent, Input_DoubleB);
            DirectionalInputTree.AddDirectionalCommand(DoubleBackEvent, Input_DoubleBAlt);
            DirectionalInputTree.AddDirectionalCommand(DoubleBackEvent, Input_DoubleBAlt2);
            DirectionalInputTree.AddDirectionalCommand(DoubleDownEvent, Input_DoubleD);
            DirectionalInputTree.AddDirectionalCommand(DoubleQuarterCircleForwardEvent, Input_DoubleQCF);
            DirectionalInputTree.AddDirectionalCommand(DoubleQuarterCircleForwardEvent, Input_DoubleQCFAlt);
            DirectionalInputTree.AddDirectionalCommand(DoubleQuarterCircleForwardEvent, Input_DoubleQCFAlt2);
        }
    
        private void CheckForBurstInput(EHBaseController.EButtonInput DeltaInput)
        {
            if ((DeltaInput & AttackInputCheck) == 0) return;
            EHBaseController.EButtonInput CurrentInput = GetCurrentInput();
            if ((CurrentInput & AttackInputCheck) == AttackInputCheck && AssociatedCharacter.CanCharacterBurst())
            {
                AssociatedActor.ActorStateMachine.SetTrigger(Anim_Burst, BufferedInputFrames);
            }
        }
    
        public FVector2Int GetInputDirection()
        {
            if (CachedController == null) return FVector2Int.Zero;
            return new FVector2Int(CachedController.GetHorizontalAxis(), CachedController.GetVerticalAxis());
        }

        private EHBaseController.EButtonInput GetCurrentInput()
        {
            EHGameState GameState = EHGameInstance.Instance.GameState;
            return CachedController.GetButtonInputAtFrame(GameState.r_CurrentFrame);
        }
    
        public bool UsesBinaryState => true;

        public virtual void WriteState(EHStateWriter Writer)
        {
            // Gura's trident subscribes to this during a match
            Writer.WriteEvent(OnButtonInputPressed, "OnButtonInputPressed");
        }

        public virtual void ReadState(EHStateReader Reader)
        {
            OnButtonInputPressed = Reader.ReadEvent<UnityAction<EHBaseController.EButtonInput, bool>>();
        }

        // Legacy holder path. Not used while UsesBinaryState is true; removed when the migration is finished
        public EHStateHolder SaveStateHolder()
        {
            characterInputStateHolder.OnButtonInputPressed = OnButtonInputPressed;
            return characterInputStateHolder;
        }

        public virtual void LoadStateHolder(EHStateHolder ReloadState)
        { 
            characterInputStateHolder = ReloadState as CharacterInputStateHolder;
            OnButtonInputPressed = characterInputStateHolder.OnButtonInputPressed;
        }
    
        // NOTE: Refactor Input
        protected class InputTree
        {
            private InputNode HeadNode = new InputNode();

            public void AddDirectionalCommand(byte DirectionalInputId, EDirectionalInput[] DirectionalInputArray)
            {
                InputNode CurrentNode = HeadNode;
                for (int i = DirectionalInputArray.Length - 1; i >= 0; --i)
                {
                    if (CurrentNode.NodeBranches[(int)DirectionalInputArray[i]] == null)
                    {
                        InputNode Temp = new InputNode();
                        CurrentNode.NodeBranches[(int)DirectionalInputArray[i]] = Temp;
                        CurrentNode = Temp;
                    }
                    else
                    {
                        CurrentNode = CurrentNode.NodeBranches[(int)DirectionalInputArray[i]];
                    }
                }
                CurrentNode.DirectionalEventId = DirectionalInputId;
            }

            public byte ValidateDirectionalInput(List<EDirectionalInput> DirectionalInputList)
            {
                InputNode CurrentNode = HeadNode;
                byte DirectionCommandId = 0;
                for (int i = 0; i < DirectionalInputList.Count; ++i)
                {
                    CurrentNode = CurrentNode.NodeBranches[(int) DirectionalInputList[i]];
                    if (CurrentNode == null)
                    {
                        return DirectionCommandId;
                    }

                    if (CurrentNode.DirectionalEventId != 0)
                    {
                        DirectionCommandId = CurrentNode.DirectionalEventId;
                    }
                }
                return DirectionCommandId;
            }

       

            private class InputNode
            {
                public byte DirectionalEventId;
                public InputNode[] NodeBranches = new InputNode[(int)EDirectionalInput.Size];
            }
        }
    }
}