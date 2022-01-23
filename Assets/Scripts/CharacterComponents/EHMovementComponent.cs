using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using EmptyHouseGames.ProjectHolo;

[RequireComponent(typeof(EHPlayableCharacter))]
public class EHMovementComponent : EHBaseActorComponent, ITickable, ISerializable
{
    
    public class EHMovementState : EHStateHolder
    {
        public float HorizontalGoalSpeed;
        public bool IsFacingLeft;
        // Does this need to be serialized?
        public FVector2Int PlayerInput;
    }

    public enum EMovementState
    {
        Walking,
        BackWalk,
        DashForward,
        BackDash,
    }

    private readonly int Anim_HorizontalInput = Animator.StringToHash("HInput");
    private readonly int Anim_VerticalInput = Animator.StringToHash("VInput");
    private readonly int Anim_Jump = Animator.StringToHash("Jump");
    private readonly int Anim_IsInAir = Animator.StringToHash("IsInAir");

    [HideInInspector]
    // Indicates the desired horizontal speed of our character
    public float AnimHorizontalSpeed = 0;
    [HideInInspector]
    // Indicates the desired Vertical speed of our character
    public float AnimVerticalSpeed = 0;
    [HideInInspector]
    public EMovementState MovementState;

    [SerializeField]
    private EHMovementState characterMovementState = new EHMovementState();
    public bool IsFacingLeft { get { return characterMovementState.IsFacingLeft; } set { characterMovementState.IsFacingLeft = value; } }
    public FVector2Int PlayerInput { get { return characterMovementState.PlayerInput; }set { characterMovementState.PlayerInput = value; } }

    [SerializeField]
    protected float MaxWalkSpeed = 5;
    [SerializeField]
    protected float MaxBackWalkSpeed = 3;
    [SerializeField]
    protected float MaxDashSpeed = 10;
    [SerializeField]
    protected float MaxBackDashSpeed = 8;

    [Header("Jump Variables")]
    [SerializeField]
    protected float JumpHeight = 1;
    [SerializeField]
    protected float JumpApexTime = 1;
    [SerializeField, HideInInspector]
    private float JumpVelocity = 1f;
    [SerializeField, HideInInspector]
    private float JumpAcceleration = 1f;

    public float HorizontalAcceleration = 25f;

    private EHPlayableCharacter AssociatedCharacter;
    private EHPhysics2D CachedPhysics;
    private bool IsInAir;

    #region monobehaviour methods
    protected override void Awake()
    {
        base.Awake();
        AssociatedCharacter = GetComponent<EHPlayableCharacter>();
    }
    private void Start()
    {
        CachedPhysics = AssociatedCharacter.CharacterPhysics;
        SetIsFacingLeft(IsFacingLeft, true);
    }

    private void OnValidate()
    {
        if (!Application.isPlaying)
        {
            SetIsFacingLeft(IsFacingLeft, true);
            if (CachedPhysics == null)
            {
                CachedPhysics = GetComponent<EHPhysics2D>();
            }
            AdjustGravityBasedOnJumpValues();
        }
    }
    #endregion monobehaviour methods
    #region override methods
    public void Tick()
    {
        SetPlayerInput();
        UpdateMovement();
    }

    MonoBehaviour ITickable.BaseBehaviour { get { return this; } }
    public EHStateHolder SaveStateHolder()
    {
        return characterMovementState;
    }

    public void LoadStateHolder(EHStateHolder ReloadedState)
    {
        characterMovementState = (EHMovementState)ReloadedState;
    }
    #endregion override methods

    private void UpdateMovement()
    {
        if (!IsInAir)
        {
            float XVelocity = CachedPhysics.Velocity.X;
            XVelocity = Mathf.MoveTowards(XVelocity, GetGoalSpeedFromMovementState() * AnimHorizontalSpeed * (IsFacingLeft ? -1 : 1), ActorDeltaTime * HorizontalAcceleration);
            CachedPhysics.Velocity = new FVector2(XVelocity, CachedPhysics.Velocity.Y);
        }
        
        if (IsInAir != (CachedPhysics.Velocity.Y != 0))
        {
            IsInAir = CachedPhysics.Velocity.Y != 0;
            AssociatedCharacter.CharacterAnimator.SetBool(Anim_IsInAir, IsInAir);
        }
    }

    private void SetPlayerInput()
    {
        int HorizontalInput = AssociatedCharacter.CharacterController.GetHorizontalAxis() * (IsFacingLeft ? -1 : 1);
        int VerticalInput = AssociatedCharacter.CharacterController.GetVerticalAxis();
        if (PlayerInput.X != HorizontalInput)
        {
            PlayerInput = new FVector2Int(HorizontalInput, PlayerInput.Y);
            AssociatedCharacter.CharacterAnimator.SetInteger(Anim_HorizontalInput, HorizontalInput);
        }
        if (PlayerInput.Y != VerticalInput)
        {
            PlayerInput = new FVector2Int(PlayerInput.X, VerticalInput);
            AssociatedCharacter.CharacterAnimator.SetInteger(Anim_VerticalInput, VerticalInput);
            if (VerticalInput > 0)
                AssociatedCharacter.CharacterAnimator.SetTrigger(Anim_Jump);
            else
                AssociatedCharacter.CharacterAnimator.ResetTrigger(Anim_Jump);
        }
    }

    // Event that will 
    public void OnJump()
    {
        CachedPhysics.Velocity = new FVector2(CachedPhysics.Velocity.X, JumpVelocity);
    }

    private void SetIsFacingLeft(bool IsFacingLeft, bool ChangeImmediately = false)
    {
        if (ChangeImmediately)
        {
            this.IsFacingLeft = IsFacingLeft;
            Vector3 LocalScale = transform.localScale;
            this.transform.localScale = new Vector3(Mathf.Abs(LocalScale.x) * (IsFacingLeft ? -1 : 1), LocalScale.y, LocalScale.z);
        }
    }

    private void AdjustGravityBasedOnJumpValues()
    {
        if (!CachedPhysics)
        {
            Debug.LogWarning("Cached Physics was null. We cannot adjut gravity value...");
            return;
        }
        float Gravity = (2 * JumpHeight) / Mathf.Pow(JumpApexTime, 2);
        JumpVelocity = Mathf.Abs(Gravity * JumpApexTime);
        JumpAcceleration = Gravity / EHPhysics2D.GravityConst;
        CachedPhysics.GravityScale = JumpAcceleration;
    }

    protected virtual float GetGoalSpeedFromMovementState()
    {
        switch (MovementState)
        {
            case EMovementState.Walking: return MaxWalkSpeed;
            case EMovementState.BackWalk: return MaxBackWalkSpeed;
            case EMovementState.DashForward: return MaxDashSpeed;
            case EMovementState.BackDash: return MaxBackDashSpeed;
            default: return MaxWalkSpeed;
        }
    }
}
