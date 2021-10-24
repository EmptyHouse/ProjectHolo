using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(EHPlayableCharacter))]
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

    public float MaxWalkSpeed = 5;
    public float MaxRunSpeed = 10;
    public float MaxInAirSpeed = 10;

    public float HorizontalAcceleration = 25f;

    private EHPlayableCharacter AssociatedCharacter;
    private EHPhysics2D CachedPhysics;
    private EHVector2Int PlayerInput;

    #region monobehaviour methods
    private void Awake()
    {
        AssociatedCharacter = GetComponent<EHPlayableCharacter>();
    }
    private void Start()
    {
        CachedPhysics = AssociatedCharacter.CharacterPhysics;
    }
    #endregion monobehaviour methods

    public void Tick()
    {
        SetPlayerInput();
    }

    private void UpdateMovement()
    {
        
    }

    private void SetPlayerInput()
    {
        int HorizontalInput = AssociatedCharacter.CharacterController.GetHorizontalAxis();
        int VerticalInput = AssociatedCharacter.CharacterController.GetVerticalAxis();
        if (PlayerInput.X != HorizontalInput)
        {
            PlayerInput.X = HorizontalInput;
            AssociatedCharacter.CharacterAnimator.SetInteger(Anim_HorizontalInput, HorizontalInput);
        }
        if (PlayerInput.Y != VerticalInput)
        {
            PlayerInput.Y = VerticalInput;
            AssociatedCharacter.CharacterAnimator.SetInteger(Anim_VerticalInput, VerticalInput);
        }
    }

    // Event that will 
    public void OnJump()
    {

    }
}
