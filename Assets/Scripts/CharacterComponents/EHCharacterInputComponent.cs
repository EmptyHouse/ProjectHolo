using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(EHPlayableCharacter))]
[RequireComponent(typeof(EHCharacterAnimator))]
public class EHCharacterInputComponent : MonoBehaviour, ITickable, ISerializable
{
    private const int Buffered_Input_Frams = 15;
    private static readonly int Anim_LightAttack = Animator.StringToHash("Light");
    private static readonly int Anim_MediumAttack = Animator.StringToHash("Medium");
    private static readonly int Anim_HeavyAttack = Animator.StringToHash("Heavy");
    private static readonly int Anim_SpecialAttack = Animator.StringToHash("Special");
    private static readonly int Anim_Dash = Animator.StringToHash("Dash");

    private static EHBaseController.EButtonInput DashInput = EHBaseController.EButtonInput.Medium | EHBaseController.EButtonInput.Heavy;

    public enum EDirectionalInputs : ushort
    {
        QCF = 0x01,
        QCB = 0x02,
        DoubleTapF = 0x04,
        DoubleTapB = 0x08,
    }

    [System.Serializable]
    private class BufferedInput
    {
        public EHBaseController.EButtonInput ButtonId;
        public int BufferedFramesRemaining;
    }

    [System.Serializable]
    private class EHCharacterInputState : EHStateHolder
    {
        public List<BufferedInput> BufferedButtonInputs = new List<BufferedInput>();
    }

    private EHCharacterInputState characterInputState = new EHCharacterInputState();
    private EHPlayableCharacter AssociatedCharacter;
    private EHBaseController CachedController;
    private EHCharacterAnimator CachedAnimator;

    #region monobehaviour methods
    private void Awake()
    {
        AssociatedCharacter = GetComponent<EHPlayableCharacter>();    
    }

    public void Start()
    {
        CachedController = AssociatedCharacter.CharacterController;
        CachedController.OnButtonPressedEvent += OnAttackInputPressed;
        CachedAnimator = AssociatedCharacter.CharacterAnimator;
    }
    #endregion monobehaviour methods

    #region override methods
    public void Tick()
    { 
       for (int i = characterInputState.BufferedButtonInputs.Count - 1; i >= 0; --i)
       {
           characterInputState.BufferedButtonInputs[i].BufferedFramesRemaining--;
           if (characterInputState.BufferedButtonInputs[i].BufferedFramesRemaining <= 0)
           {
               EndTriggerAttackInput(i);
           }
       }

       if (CachedController.GetButtonDown(DashInput))
       {
            CachedAnimator.SetTrigger(GetAnimHashFromDirectionalInput(EDirectionalInputs.DoubleTapF));
       }
    }

    MonoBehaviour ITickable.BaseBehaviour { get { return this; } }

    private void OnAttackInputPressed(EHBaseController.EButtonInput ButtonInput)
    {
        TriggerAttackInput(ButtonInput);
    }

    public EHStateHolder SaveStateHolder()
    {
        return null;
    }

    public void LoadStateHolder(EHStateHolder ReloadedState)
    {
        
    }
    #endregion override methods

    private void TriggerAttackInput(EHBaseController.EButtonInput ButtonInput)
    {
        int AnimationHash = GetAnimHashFromInput(ButtonInput);
        if (AnimationHash == 0) return;

        CachedAnimator.SetTrigger(AnimationHash);
       foreach (BufferedInput bufferedInput in characterInputState.BufferedButtonInputs)
       {
           if (bufferedInput.ButtonId == ButtonInput)
           {
               bufferedInput.BufferedFramesRemaining = Buffered_Input_Frams;
               return;
           }
       }
       characterInputState.BufferedButtonInputs.Add(new BufferedInput()
       {
           ButtonId = ButtonInput,
           BufferedFramesRemaining = Buffered_Input_Frams,
       });
    }

    private void EndTriggerAttackInput(int BufferListIndex)
    {
        CachedAnimator.ResetTrigger(GetAnimHashFromInput(characterInputState.BufferedButtonInputs[BufferListIndex].ButtonId));
        characterInputState.BufferedButtonInputs.RemoveAt(BufferListIndex);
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

    private static int GetAnimHashFromDirectionalInput(EDirectionalInputs DirectionalInput)
    {
        switch (DirectionalInput)
        {
            case EDirectionalInputs.DoubleTapF: return Anim_Dash;
        }
        return 0;
    }
}
