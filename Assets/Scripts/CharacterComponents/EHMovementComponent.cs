using UnityEngine;
using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.GameplayEffects;
using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.Network;
using EmptyHouseGames.ProjectHolo.Physics;
using EmptyHouseGames.ProjectHolo.SpecialFX;

namespace  EmptyHouseGames.ProjectHolo.CharacterComponent
{
    [RequireComponent(typeof(EHPlayableCharacter))]
    public class EHMovementComponent : EHCharacterComponent, ITickable, ISerializable, IPostLoadSerializable, IEHAnimatedFields
    {
        #region classes
        private class EHMovementStateHolder
        {
            // Whether or not our character facing left
            public bool IsFacingLeft;
            // The number of times our character has double jumped
            public byte CurrentDoubleJumpCount;
            // Number of dashes that we have performed in the air
            public byte AirDashCount;
            public FVector2Int PlayerInput;
            public FVector2Int RawPlayerInput;
            public bool IsInAir;
            public float MaxCustomSpeed;
            // Written by the Unity Animator from animation curves, not by our code. Saved so a rollback restores them
            public float AnimHorizontalSpeed;
            public float AnimVerticalSpeed;
            public EMovementState AnimMovementState;
            // AnimIgnoreMovementUpdate: set by the knockback effect while it controls the character's velocity
            public bool IgnoreMovementUpdate;
        }
        #endregion classes

        #region enums
        // NOTE: May need to think of a way to add additional movement states for specific characters
        public enum EMovementState
        {
            Walking = 0x00,
            BackWalk = 0x01,
            DashForward = 0x02,
            DashBack = 0x03,
            AirDashForward = 0x04,
            AirDashBack = 0x05,
            Custom = 0x06,
        }
        #endregion enums

        #region const values
        // Animator controller values
        private static readonly int Anim_VerticalVelocity = Animator.StringToHash("VVelocity");
        private static readonly int Anim_Jump = Animator.StringToHash("Jump");
        private static readonly int Anim_IsInAir = Animator.StringToHash("IsInAir");
        private static readonly int Anim_DashForward = Animator.StringToHash("DashF");
        private static readonly int Anim_DashBackward = Animator.StringToHash("DashB");
        private static readonly int Anim_HorizontalInput = Animator.StringToHash("HInput");
        #endregion const values
        
        // Indicates the desired horizontal speed of our character
        [HideInInspector] public float AnimHorizontalSpeed = 0;
        // Indicates the desired Vertical speed of our character
        [HideInInspector] public float AnimVerticalSpeed = 0;
        [HideInInspector] public EMovementState AnimMovementState;
        // Indicates whether we are in a state that allows us to change directions
        [HideInInspector] public bool AnimCanChangeDirections;

        #region animated fields
        private static readonly int AnimHorizontalSpeedHash = Animator.StringToHash(nameof(AnimHorizontalSpeed));
        private static readonly int AnimMovementStateHash = Animator.StringToHash(nameof(AnimMovementState));
        private static readonly int AnimCanChangeDirectionsHash = Animator.StringToHash(nameof(AnimCanChangeDirections));

        public bool SetAnimatedField(int FieldHash, float Value)
        {
            if (FieldHash == AnimHorizontalSpeedHash) AnimHorizontalSpeed = Value;
            else if (FieldHash == AnimMovementStateHash) AnimMovementState = (EMovementState)Mathf.RoundToInt(Value);
            else if (FieldHash == AnimCanChangeDirectionsHash) AnimCanChangeDirections = Value > 0.5f;
            else return false;
            return true;
        }

        public bool TryGetAnimatedField(int FieldHash, out float Value)
        {
            if (FieldHash == AnimHorizontalSpeedHash) Value = AnimHorizontalSpeed;
            else if (FieldHash == AnimMovementStateHash) Value = (int)AnimMovementState;
            else if (FieldHash == AnimCanChangeDirectionsHash) Value = AnimCanChangeDirections ? 1f : 0f;
            else
            {
                Value = 0f;
                return false;
            }
            return true;
        }
        #endregion animated fields
        [HideInInspector] public bool AnimIgnoreMovementUpdate;

        [SerializeField]
        private EHMovementStateHolder MovementStateHolder = new EHMovementStateHolder();
        public bool r_IsFacingLeft 
        {
            get => MovementStateHolder.IsFacingLeft;
            set => MovementStateHolder.IsFacingLeft = value;
        }
        private byte r_CurrentDoubleJumpCount 
        {
            get => MovementStateHolder.CurrentDoubleJumpCount;
            set => MovementStateHolder.CurrentDoubleJumpCount = value;
        }
        private byte r_AirDashCount 
        {
            get => MovementStateHolder.AirDashCount;
            set => MovementStateHolder.AirDashCount = value;
        }
        // Adjusted directional input that the player is currently holding. Sets the x value based on the character's direction
        private FVector2Int r_PlayerInput
        {
            get => MovementStateHolder.PlayerInput; 
            set => MovementStateHolder.PlayerInput = value;
        }
        // The raw direction that the player is currently holding down
        private FVector2Int r_RawPlayerInput
        {
            get => MovementStateHolder.RawPlayerInput;
            set => MovementStateHolder.RawPlayerInput = value;
        }

        public bool r_IsInAir
        {
            get => MovementStateHolder.IsInAir; 
            private set => MovementStateHolder.IsInAir = value;
        }

        private float r_MaxCustomSpeed
        {
            get => MovementStateHolder.MaxCustomSpeed;
            set => MovementStateHolder.MaxCustomSpeed = value;
        }
        

        [Header("Ground Movement")]
        [SerializeField] protected float MaxWalkSpeed = 5;
        [SerializeField] protected float MaxBackWalkSpeed = 3;
        [SerializeField] protected float MaxDashSpeed = 10;
        [SerializeField] protected float MaxBackDashSpeed = 8;

        [Header("Air Movement")]
        [SerializeField] protected float MaxAirDashSpeed = 10;
        [SerializeField] protected float MaxBackAirDashSpeed = 8;
        [SerializeField] protected byte MaxAirDashes = 1;
        [SerializeField] private EHEffect DashForwardEffect;
        [SerializeField] private EHEffect DashBackEffect;

        [Header("Jump Variables")]
        [SerializeField] protected float JumpHeight = 1;
        [SerializeField] protected float JumpApexTime = 1;
        [SerializeField] protected float HorizontalJumpSpeed = 5f;
        [SerializeField, HideInInspector] private float JumpVelocity = 1f;
        [SerializeField, HideInInspector] private float JumpAcceleration = 1f;
        [SerializeField] protected byte MaxDoubleJumps = 1;

        [Header("Tech Variables")] 
        [SerializeField, Tooltip("The direction that our character will be pushed when performing a tech")] 
        private FVector2 TechVelocity = new FVector2(10, 10);
        [SerializeField] private FVector2 BackTechVelocity = new FVector2(10, 10);
        [SerializeField] private float HorizontalAcceleration = 25f;

        private EHPhysics2D CachedPhysics;
        

        #region monobehaviour methods
        private void Start()
        {
            CachedPhysics = AssociatedCharacter.ActorPhysics;
            SetIsFacingLeft(r_IsFacingLeft, true);
        }

        private void OnValidate()
        {
            if (Application.isPlaying) return;
            
            if (CachedPhysics == null)
            {
                CachedPhysics = GetComponent<EHPhysics2D>();
            }
            AdjustGravityBasedOnJumpValues();
        }
        #endregion monobehaviour methods
        
        #region override methods
        public void Tick()
        {
            if (r_IsInAir != (GetActorPosition().Y > 0f))
            {
                r_IsInAir = GetActorPosition().Y > 0f;
                if (!r_IsInAir)
                {
                    r_CurrentDoubleJumpCount = 0;
                    r_AirDashCount = 0;
                }
                AssociatedCharacter.ActorStateMachine.SetBool(Anim_IsInAir, r_IsInAir);
                AssociatedActor.ActorStateMachine.ResetTrigger(Anim_Jump);
            }
            
            SetPlayerInput();
            if (!AnimIgnoreMovementUpdate)
            {
                UpdateMovement();
            }
            AssociatedCharacter.ActorStateMachine.SetFloat(Anim_VerticalVelocity, CachedPhysics.r_Velocity.Y);
        }

        MonoBehaviour ITickable.BaseBehaviour => this;
        public void WriteState(EHStateWriter Writer)
        {
            Writer.Write(MovementStateHolder.IsFacingLeft, "IsFacingLeft");
            Writer.Write(MovementStateHolder.CurrentDoubleJumpCount, "CurrentDoubleJumpCount");
            Writer.Write(MovementStateHolder.AirDashCount, "AirDashCount");
            Writer.Write(MovementStateHolder.PlayerInput, "PlayerInput");
            Writer.Write(MovementStateHolder.RawPlayerInput, "RawPlayerInput");
            Writer.Write(MovementStateHolder.IsInAir, "IsInAir");
            Writer.Write(MovementStateHolder.MaxCustomSpeed, "MaxCustomSpeed");
            // Written by the Animator from animation curves, so saved from the live fields
            Writer.Write(AnimHorizontalSpeed, "AnimHorizontalSpeed");
            Writer.Write(AnimVerticalSpeed, "AnimVerticalSpeed");
            Writer.Write((int)AnimMovementState, "AnimMovementState");
            Writer.Write(AnimIgnoreMovementUpdate, "AnimIgnoreMovementUpdate");
        }

        public void ReadState(EHStateReader Reader)
        {
            MovementStateHolder.IsFacingLeft = Reader.ReadBool();
            MovementStateHolder.CurrentDoubleJumpCount = Reader.ReadByte();
            MovementStateHolder.AirDashCount = Reader.ReadByte();
            MovementStateHolder.PlayerInput = Reader.ReadVector2Int();
            MovementStateHolder.RawPlayerInput = Reader.ReadVector2Int();
            MovementStateHolder.IsInAir = Reader.ReadBool();
            MovementStateHolder.MaxCustomSpeed = Reader.ReadFloat();
            // The Animator-driven values are kept in the holder and applied in OnAllStatesLoaded, after the state
            // machine has re-evaluated the Animator (which overwrites them)
            MovementStateHolder.AnimHorizontalSpeed = Reader.ReadFloat();
            MovementStateHolder.AnimVerticalSpeed = Reader.ReadFloat();
            MovementStateHolder.AnimMovementState = (EMovementState)Reader.ReadInt();
            MovementStateHolder.IgnoreMovementUpdate = Reader.ReadBool();
            // Set by gameplay code (knockback), not by the Animator, so restore it right away
            AnimIgnoreMovementUpdate = MovementStateHolder.IgnoreMovementUpdate;
        }

        // The state machine's ReadState re-evaluates the Animator, which writes these fields with values for the
        // wrong moment. Put back the values we had when this state was saved once everything has loaded.
        public void OnAllStatesLoaded()
        {
            AnimHorizontalSpeed = MovementStateHolder.AnimHorizontalSpeed;
            AnimVerticalSpeed = MovementStateHolder.AnimVerticalSpeed;
            AnimMovementState = MovementStateHolder.AnimMovementState;
        }
        #endregion override methods

        private void UpdateMovement()
        {
            // May need to revisit this to figure out a better way to update movement
            if (!r_IsInAir || AnimMovementState != EMovementState.Walking)
            {
                float XVelocity = CachedPhysics.r_Velocity.X;
                XVelocity = Mathf.MoveTowards(XVelocity, GetGoalSpeedFromMovementState() * AnimHorizontalSpeed * (r_IsFacingLeft ? -1 : 1), ActorDeltaTime * HorizontalAcceleration);
                CachedPhysics.r_Velocity = new FVector2(XVelocity, CachedPhysics.r_Velocity.Y);
            }
        }

        private void SetPlayerInput()
        {
            int X = AssociatedCharacter.CharacterController.GetHorizontalAxis();
            int Y = AssociatedCharacter.CharacterController.GetVerticalAxis();
            r_RawPlayerInput = new FVector2Int(X, Y);
            
            int AdjustedHorizontalInput = r_RawPlayerInput.X * (r_IsFacingLeft ? -1 : 1);
            if (r_PlayerInput.X != AdjustedHorizontalInput)
            {
                r_PlayerInput = new FVector2Int(AdjustedHorizontalInput, r_PlayerInput.Y);
            }
            if (r_PlayerInput.Y == r_RawPlayerInput.Y) return;
            // AssociatedCharacter.CharacterAnimator.SetInteger(Anim_VerticalInput, Y);
            r_PlayerInput = new FVector2Int(r_PlayerInput.X, r_RawPlayerInput.Y);
            if (r_PlayerInput.Y > 0 && CanDoubleJump())
            {
                AssociatedCharacter.ActorStateMachine.SetTrigger(Anim_Jump, EHCharacterInputComponent.BufferedInputFrames);
            }
        }

        #region animation events
        public void OnJump()
        {
            if (!r_IsInAir)
            {
                EHHitFX VisualFX = AssociatedActor.SpawnActor(EHGameInstance.Instance.VisualFX, GetActorPosition());
                VisualFX?.StartHitFX(EHitFXType.JumpEffect, !r_IsFacingLeft);
            }
            if (r_IsInAir) ++r_CurrentDoubleJumpCount;
            float JumpHorizontalSpeed = r_RawPlayerInput.X * HorizontalJumpSpeed;
            if (r_RawPlayerInput.X != 0)
            {
                float InputDirectionSign = Mathf.Sign(r_RawPlayerInput.X);
                // If our current speed is faster than our default jump horizontal speed we will retain momentum instead
                if (InputDirectionSign * CachedPhysics.r_Velocity.X > InputDirectionSign * JumpHorizontalSpeed)
                {
                    JumpHorizontalSpeed = CachedPhysics.r_Velocity.X;
                }
            }
            CachedPhysics.r_Velocity = new FVector2(JumpHorizontalSpeed, JumpVelocity);
            AssociatedCharacter.ActorStateMachine.ResetTrigger(Anim_Jump);
        }

        public virtual void OnStandingForwardDash()
        {
            AssociatedActor.EffectManagerComponent.RemoveEffectByType(EEffectType.Knockback);
            SetAdjustedDirectionalVelocity(new FVector2(MaxDashSpeed, 0));
        }

        public void OnStandingBackDash()
        {
            AssociatedActor.EffectManagerComponent.RemoveEffectByType(EEffectType.Knockback);
            SetAdjustedDirectionalVelocity(new FVector2(-MaxBackDashSpeed, 0));
        }

        public void OnAirDashForward()
        {
            EHEffect DashEffect = EHGameInstance.Instance.SpawnPoolManager.SpawnEffect(DashForwardEffect);
            GetAssociatedActor().EffectManagerComponent.ApplyEffect(DashEffect);
            ++r_AirDashCount;
            EHHitFX DashFX = AssociatedActor.SpawnActor(EHGameInstance.Instance.VisualFX, GetActorPosition() + FVector2.Up * 2);
            DashFX.StartHitFX(EHitFXType.Dash, !r_IsFacingLeft);
        }
        
        public void OnAirDashBack()
        {
            // SetAdjustedDirectionalVelocity(new FVector2(-MaxBackAirDashSpeed, 0));
            EHEffect DashEffect = EHGameInstance.Instance.SpawnPoolManager.SpawnEffect(DashBackEffect);
            GetAssociatedActor().EffectManagerComponent.ApplyEffect(DashEffect);
            ++r_AirDashCount;
            EHHitFX DashFX = AssociatedActor.SpawnActor(EHGameInstance.Instance.VisualFX, GetActorPosition() + FVector2.Up * 2);
            DashFX.StartHitFX(EHitFXType.Dash, r_IsFacingLeft);
        }

        public void OnBeginDashForward()
        {
            SetAdjustedDirectionalVelocity(new FVector2(MaxDashSpeed, 0));
        }

        public void OnBeginDashBack()
        {
            SetAdjustedDirectionalVelocity(new FVector2(-MaxBackDashSpeed, 0));
        }

        public void OnBeginWalkForward()
        {
            SetAdjustedDirectionalVelocity(new FVector2(MaxWalkSpeed, 0));
        }

        public void OnWalkBack()
        {
            SetAdjustedDirectionalVelocity(new FVector2(-MaxBackWalkSpeed, 0));
        }

        public void OnAirStopMovement()
        {
            SetAdjustedDirectionalVelocity(FVector2.Zero);
            AssociatedActor.EffectManagerComponent.RemoveEffectByType(EEffectType.Dash);
        }

        public void OnCharacterTech()
        {
            FVector2 TechKnockbackDirection = r_PlayerInput.X > 0 ? TechVelocity : BackTechVelocity;
            if (r_PlayerInput.X == 0)
            {
                TechKnockbackDirection.X = 0;
                if (r_IsInAir) 
                    TechKnockbackDirection.Y = 0;
            }
            else
            {
                TechKnockbackDirection.X *= Mathf.Sign(r_RawPlayerInput.X);
            }
            CachedPhysics.r_Velocity = TechKnockbackDirection;
            
            EHHitFX VisualFX = AssociatedActor.SpawnActor(EHGameInstance.Instance.VisualFX, GetActorPosition());
            VisualFX?.StartHitFX(EHitFXType.TechEffect);
        }

        public void OnCharacterEndTech()
        {
           // CachedPhysics.Velocity = new FVector2(0, CachedPhysics.Velocity.Y);
        }
        #endregion animation events

        private void SetAdjustedDirectionalVelocity(FVector2 DesiredVelocity)
        {
            DesiredVelocity.X = (r_IsFacingLeft ? -1 : 1) * DesiredVelocity.X;
            CachedPhysics.r_Velocity = DesiredVelocity;
        }

        private bool CanDoubleJump()
        {
            return r_CurrentDoubleJumpCount < MaxDoubleJumps;
        }
        
        public void AttemptDash(bool IsBackDash, int DashBuffer)
        {
            if (r_IsInAir && r_AirDashCount >= MaxAirDashes) return;
            AssociatedCharacter.ActorStateMachine.SetTrigger(IsBackDash ? Anim_DashBackward : Anim_DashForward, DashBuffer);
        }

        public void SetIsFacingLeft(bool IsFacingLeft, bool ChangeImmediately = false)
        {
            if (!ChangeImmediately && !AnimCanChangeDirections) return;
            
            this.r_IsFacingLeft = IsFacingLeft;
            FVector2 LocalScale = GetActorLocalScale();
            SetActorLocalScale(new FVector2(Mathf.Abs(LocalScale.X) * (IsFacingLeft ? -1 : 1), LocalScale.Y));
            AssociatedCharacter.ActorStateMachine.SetInteger(Anim_HorizontalInput, (IsFacingLeft ? -1 : 1) * 
                AssociatedCharacter.CharacterController.GetHorizontalAxis());
        }

        private void AdjustGravityBasedOnJumpValues()
        {
            if (!CachedPhysics)
            {
                Debug.LogWarning("Cached Physics was null. We cannot adjust gravity value...");
                return;
            }
            float Gravity = (2 * JumpHeight) / Mathf.Pow(JumpApexTime, 2);
            JumpVelocity = Mathf.Abs(Gravity * JumpApexTime);
                JumpAcceleration = Gravity / EHPhysics2D.GravityConst;
            CachedPhysics.GravityScale = JumpAcceleration;
        }

        protected virtual float GetGoalSpeedFromMovementState()
        {
            return AnimMovementState switch
            {
                EMovementState.Walking => MaxWalkSpeed,
                EMovementState.BackWalk => MaxBackWalkSpeed,
                EMovementState.DashForward => MaxDashSpeed,
                EMovementState.DashBack => MaxBackDashSpeed,
                EMovementState.AirDashForward => MaxAirDashSpeed,
                EMovementState.AirDashBack => MaxBackAirDashSpeed,
                EMovementState.Custom => r_MaxCustomSpeed,
                _ => MaxWalkSpeed
            };
        }

        public void SetMaxCustomSpeed(float MaxCustomSpeed)
        {
            this.r_MaxCustomSpeed = MaxCustomSpeed;
        }

        public void OnSetVelocityImmediate()
        {
            float XVelocity = GetGoalSpeedFromMovementState(); 
            XVelocity *= AnimHorizontalSpeed * (r_IsFacingLeft ? -1f : 1f);
            CachedPhysics.r_Velocity = new FVector2(XVelocity, CachedPhysics.r_Velocity.Y);
        }
    }
}

