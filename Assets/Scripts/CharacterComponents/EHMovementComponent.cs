using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHMovementComponent : MonoBehaviour, ITickable
{
    public class MovementState : EHStateHolder
    {
        public float HorizontalGoal;
        public EMovementState CurrentState;
    }

    public enum EMovementState
    {
        Standing = 0,
        Crouching = 1,
        InAir = 2,
    }

    private readonly int Anim_HorizontalInput = Animator.StringToHash("Horizontal");
    private readonly int Anim_VerticalInput = Animator.StringToHash("Vertical");

    [HideInInspector]
    // Indicates the desired horizontal speed of our character
    public float AnimHorizontalSpeed = 0;
    [HideInInspector]
    // Indicates the desired Vertical speed of our character
    public float AnimVerticalSpeed = 0;
    [HideInInspector]
    // Indicates that our movement is locked to our animation
    public bool AnimLockedMovement = false;

    public float HorizontalAcceleration;
    public float VerticalAcceleration;

    private EHPlayableCharacter AssociatedCharacter;
    private EHVector2Int PlayerInput;

    #region monobehaviour methods
    private void Awake()
    {
        AssociatedCharacter = GetComponent<EHPlayableCharacter>();
    }
    #endregion monobehaviour methods

    public void Tick()
    {
        SetHorizontalInput(AssociatedCharacter.CharacterController.GetHorizontalAxis());
    }

    private void UpdateMovement()
    {

    }

    private void SetHorizontalInput(int HorizontalInput)
    {
        if (PlayerInput.X != HorizontalInput)
        {
            PlayerInput.X = HorizontalInput;
            AssociatedCharacter.CharacterAnimator.SetInteger(HorizontalInput, HorizontalInput);
        }
    }

    // Event that will 
    public void OnJump()
    {

    }
}
