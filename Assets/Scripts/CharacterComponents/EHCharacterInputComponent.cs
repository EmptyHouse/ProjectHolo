using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using EmptyHouseGames.ProjectHolo;

[RequireComponent(typeof(EHPlayableCharacter))]
[RequireComponent(typeof(EHCharacterAnimator))]
public class EHCharacterInputComponent : EHBaseActorComponent, ITickable
{
    private const EHBaseController.EButtonInput ValidateDirecationalInput = EHBaseController.EButtonInput.Up | EHBaseController.EButtonInput.Down | EHBaseController.EButtonInput.Left | EHBaseController.EButtonInput.Right;
    private const int Buffered_Input_Frames = 8;
    private const int Directional_Input_Buffer = 15;
    private static readonly int Anim_LightAttack = Animator.StringToHash("Light");
    private static readonly int Anim_MediumAttack = Animator.StringToHash("Medium");
    private static readonly int Anim_HeavyAttack = Animator.StringToHash("Heavy");
    private static readonly int Anim_SpecialAttack = Animator.StringToHash("Special");
    private static readonly int Anim_QCF = Animator.StringToHash("QCF");// Quarter Circle Forward
    private static readonly int Anim_QCB = Animator.StringToHash("QCB");// Quarter Circle Back
    private static readonly int Anim_DoubleF = Animator.StringToHash("DoubleF");// Double Tap Forward
    private static readonly int Anim_DoubleB = Animator.StringToHash("DoubleB");// Double Tap Back
    private static readonly int Anim_DoubleD = Animator.StringToHash("DoubleD");// Double Tap Down

    #region const directional inputs
    private readonly EDirectionalInput[] DoubleF_Input = { EDirectionalInput.Forward, EDirectionalInput.Neutral, EDirectionalInput.Forward };
    private readonly EDirectionalInput[] DoubleB_Input = { EDirectionalInput.Back, EDirectionalInput.Neutral, EDirectionalInput.Back };
    private readonly EDirectionalInput[] DoubleD_Input = { EDirectionalInput.Down, EDirectionalInput.Neutral, EDirectionalInput.Down };
    private readonly EDirectionalInput[] QCF_Input = { EDirectionalInput.Down, EDirectionalInput.DownForward, EDirectionalInput.Forward };
    private readonly EDirectionalInput[] QCB_Input = { EDirectionalInput.Down, EDirectionalInput.DownBack, EDirectionalInput.Back };
    #endregion const directional inputs

    public enum EDirectionalInput : byte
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

    [System.Serializable]
    protected struct FBufferedInput
    {
        public int AnimationId;
        public int BufferEndFrame;
    }

    [System.Serializable]
    private class EHCharacterInputState : EHStateHolder
    {
        public LinkedList<FBufferedInput> BufferedButtonInputs = new LinkedList<FBufferedInput>();
    }

    private EHCharacterInputState characterInputState = new EHCharacterInputState();
    private EHPlayableCharacter AssociatedCharacter;
    private EHBaseController CachedController;
    private EHCharacterAnimator CachedAnimator;
    private InputTree DirectionalInputTree;
    protected LinkedList<FBufferedInput> BufferedButtonInputs { get { return characterInputState.BufferedButtonInputs; } set { characterInputState.BufferedButtonInputs = value; } }

    #region monobehaviour methods
    protected override void Awake()
    {
        base.Awake();
        AssociatedCharacter = GetComponent<EHPlayableCharacter>();
        GenerateDirectionalInputTree();
    }

    public void Start()
    {
        CachedController = AssociatedCharacter.CharacterController;
        CachedController.OnButtonPressedEvent += OnPressedInputEvent;
        CachedController.OnButtonReleasedEvent += OnReleaseInputEvent;
        CachedAnimator = AssociatedCharacter.CharacterAnimator;
    }
    #endregion monobehaviour methods

    #region override methods
    public void Tick()
    {
        LinkedListNode<FBufferedInput> CurrentNode = BufferedButtonInputs.First;
        while (CurrentNode != null && CurrentNode.Value.BufferEndFrame <= EHGameInstance.Instance.GameState.CurrentFrame)
        {
            EndTriggerAttackInput(CurrentNode.Value.AnimationId);
            if (CurrentNode.Next != null)
            {
                CurrentNode = CurrentNode.Next;
                BufferedButtonInputs.Remove(CurrentNode.Previous);
            }
            else
            {
                BufferedButtonInputs.Remove(CurrentNode);
                CurrentNode = null;
            }
        }
    }

    MonoBehaviour ITickable.BaseBehaviour { get { return this; } }
    #endregion override methods

    private void OnPressedInputEvent(EHBaseController.EButtonInput DeltaButtonInput)
    {

        int AnimationHash = GetAnimHashFromInput(DeltaButtonInput);
        CheckDirectionalInputs(DeltaButtonInput);
        if (AnimationHash == 0) return;

        BeginTriggerAttackInput(AnimationHash);
    }

    private void OnReleaseInputEvent(EHBaseController.EButtonInput DeltaButtonInput)
    {
        //CheckDirectionalInputs(DeltaButtonInput);
    }

    private void CheckDirectionalInputs(EHBaseController.EButtonInput DeltaButtonInput)
    {
        
        // Check that the button event was related to a directional input
        if ((DeltaButtonInput & ValidateDirecationalInput) == EHBaseController.EButtonInput.None)
        {
            return;
        }
        //Generate list of directional inputs and check against tree
        int CurrentFrame = EHGameInstance.Instance.GameState.CurrentFrame;
        int EndSearchFrame = Mathf.Max(CurrentFrame - Directional_Input_Buffer, 0);

        EHBaseController.EButtonInput LastButtonInput = CachedController.GetButtonInputAtFrame(CurrentFrame) & ValidateDirecationalInput;
        EHBaseController.EButtonInput CompareButtonInput;
        EDirectionalInput LastDirectionalInput = ButtonInputToDirectionalInput(LastButtonInput);
        List<EDirectionalInput> DirectionalInputList = new List<EDirectionalInput>();
        DirectionalInputList.Add(LastDirectionalInput);
        for (int i = CurrentFrame; i > EndSearchFrame; --i)
        {
            CompareButtonInput = CachedController.GetButtonInputAtFrame(i) & ValidateDirecationalInput;
            if (CompareButtonInput != LastButtonInput)
            {
                DirectionalInputList.Add(ButtonInputToDirectionalInput(CompareButtonInput));
                LastButtonInput = CompareButtonInput;
            }
        }
        int AnimationHash = DirectionalInputTree.ValidateDirectionalInput(DirectionalInputList);
        if (AnimationHash != 0)
        {
            BeginTriggerAttackInput(AnimationHash);
        }
    }

    private EDirectionalInput ButtonInputToDirectionalInput(EHBaseController.EButtonInput ButtonInput)
    {
        int DirectionalInput = (int)EDirectionalInput.Neutral;
        DirectionalInput += ((EHBaseController.EButtonInput.Up & ButtonInput) != 0) ? 3 : 0;
        DirectionalInput -= ((EHBaseController.EButtonInput.Down & ButtonInput) != 0) ? 3 : 0;
        DirectionalInput += (((EHBaseController.EButtonInput.Right & ButtonInput) != 0) ? 1 : 0) * (int)Mathf.Sign(transform.localScale.x);
        DirectionalInput -= (((EHBaseController.EButtonInput.Left & ButtonInput) != 0) ? 1 : 0) * (int)Mathf.Sign(transform.localScale.x);
        return (EDirectionalInput)DirectionalInput;
    }

    private void EndTriggerAttackInput(int AnimationId)
    {
        CachedAnimator.ResetTrigger(AnimationId);
    }

    private void BeginTriggerAttackInput(int AnimationId)
    {
        LinkedListNode<FBufferedInput> CurrentNode = BufferedButtonInputs.First;
        // We will remove from our buffered input list if it is already being buffered
        while (CurrentNode != null)
        {
            if (CurrentNode.Value.AnimationId == AnimationId)
            {
                BufferedButtonInputs.Remove(CurrentNode);
                break;
            }
            CurrentNode = CurrentNode.Next;
        }
        CachedAnimator.SetTrigger(AnimationId);
        //Add our Buffered input to our buffer list
        characterInputState.BufferedButtonInputs.AddLast(new FBufferedInput()
        {
            AnimationId = AnimationId,
            BufferEndFrame = EHGameInstance.Instance.GameState.CurrentFrame + Buffered_Input_Frames,
        });
    }

    private static int GetAnimHashFromInput(EHBaseController.EButtonInput ButtonInput)
    {
        switch (ButtonInput)
        {
            case EHBaseController.EButtonInput.Light: return Anim_LightAttack;
            case EHBaseController.EButtonInput.Medium: return Anim_MediumAttack;
            case EHBaseController.EButtonInput.Heavy: return Anim_HeavyAttack;
            case EHBaseController.EButtonInput.Special: return Anim_SpecialAttack;
        }
        return 0;
    }



    protected virtual void GenerateDirectionalInputTree()
    {
        DirectionalInputTree = new InputTree();
        DirectionalInputTree.AddDirectionalCommand(Anim_QCF, QCF_Input);
        DirectionalInputTree.AddDirectionalCommand(Anim_QCB, QCB_Input);
        DirectionalInputTree.AddDirectionalCommand(Anim_DoubleF, DoubleF_Input);
        DirectionalInputTree.AddDirectionalCommand(Anim_DoubleB, DoubleB_Input);
        DirectionalInputTree.AddDirectionalCommand(Anim_DoubleD, DoubleD_Input);
    }

    private class InputTree
    {
        private InputNode HeadNode = new InputNode();

        public void AddDirectionalCommand(int DirectionalInputId, EDirectionalInput[] DirectionalInputArray)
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
            CurrentNode.AnimationValue = DirectionalInputId;
        }

        public int ValidateDirectionalInput(List<EDirectionalInput> DirectionalInputList)
        {
            InputNode CurrentNode = HeadNode;
            int DirectionCommandId = 0;
            for (int i = 0; i < DirectionalInputList.Count; ++i)
            {
                CurrentNode = CurrentNode.NodeBranches[(int)DirectionalInputList[i]];
                if (CurrentNode == null)
                {
                    return DirectionCommandId;
                }
                if (CurrentNode.AnimationValue != 0)
                {
                    DirectionCommandId = CurrentNode.AnimationValue;
                }
            }
            return 0;
        }

        private class InputNode
        {
            public int AnimationValue;
            public InputNode[] NodeBranches = new InputNode[(int)EDirectionalInput.Size];
        }
    }
}
