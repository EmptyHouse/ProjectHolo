using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(EHPlayableCharacter))]
[RequireComponent(typeof(EHCharacterAnimator))]
public class EHCharacterInputComponent : MonoBehaviour, ITickable, ISerializable
{
    private readonly int Anim_LightAttack = Animator.StringToHash("Light");
    private readonly int Anim_MediumAttack = Animator.StringToHash("Medium");
    private readonly int Anim_HeavyAttack = Animator.StringToHash("Heavy");
    private readonly int Anim_SpecialAttack = Animator.StringToHash("Special");

    private struct BufferedInputs
    {

        public int BufferedFramesRemaining;
    }

    public class CharacterInputState : EHStateHolder
    {

    }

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
        CachedAnimator = AssociatedCharacter.CharacterAnimator;
    }
    #endregion monobehaviour methods

    #region override methods
    public void Tick()
    {
        if (CachedController.GetButtonDown(EHBaseController.EButtonInput.Light))
        {
            CachedAnimator.SetTrigger(Anim_LightAttack);
        }
        if (CachedController.GetButtonDown(EHBaseController.EButtonInput.Medium))
        {
            CachedAnimator.SetTrigger(Anim_MediumAttack);
        }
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

    }
}
