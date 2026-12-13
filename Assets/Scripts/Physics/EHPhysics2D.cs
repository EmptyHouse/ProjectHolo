using UnityEngine;

using EmptyHouseGames.ProjectHolo.CharacterComponent;
using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.Network;

namespace EmptyHouseGames.ProjectHolo.Physics
{
    public class EHPhysics2D : EHActorComponent, ISerializable, IEHAnimatedFields
{
    #region const values
    public const float GravityConst = 9.8f;
    #endregion

    private class EHPhysicsState
    {
        public FVector2 Velocity;
        public bool UseGravity;
        public float GravityScale;
        public bool UseTerminalVelocity;
        public float TerminalVelocity;
    }
    private EHPhysicsState physicsStateHolder = new EHPhysicsState();
    
    public FVector2 r_Velocity 
    { 
        get => physicsStateHolder.Velocity; 
        set => physicsStateHolder.Velocity = value;  
    }
    
    [Tooltip("Toggles whether or not we want to limit the fall speed of our character. If set to false, our character will continuously increase velocity until they touch the ground")]
    [SerializeField] private bool UseTerminalVelocity = false;

    
    
    [Tooltip("The maximum fall velocity our character can reach before we cap out")]
    [SerializeField] private float TerminalVelocity = 10;

    
    
    [Tooltip("The Scale at which we will apply gravity to our character")]
    public float GravityScale = 1;
    [Tooltip("If this is false we will not update velocity based on gravity")]
    [SerializeField] private bool UseGravity = true;

    #region animated fields
    private static readonly int UseGravityHash = Animator.StringToHash(nameof(UseGravity));

    // Like the Animator, this writes the serialized field directly and not r_UseGravity
    public bool SetAnimatedField(int FieldHash, float Value)
    {
        if (FieldHash != UseGravityHash) return false;
        UseGravity = Value > 0.5f;
        return true;
    }

    public bool TryGetAnimatedField(int FieldHash, out float Value)
    {
        Value = UseGravity ? 1f : 0f;
        return FieldHash == UseGravityHash;
    }
    #endregion animated fields
    
    private bool r_UseTerminalVelocity
    {
        get => physicsStateHolder.UseTerminalVelocity;
        set => physicsStateHolder.UseTerminalVelocity = value;
    }
    
    private float r_TerminalVelocity
    {
        get => physicsStateHolder.TerminalVelocity;
        set => physicsStateHolder.TerminalVelocity = value;
    }

    public bool r_UseGravity
    {
        get => UseGravity;
        set
        {
            physicsStateHolder.UseGravity = value;
            UseGravity = value;
        }
    }

    public float r_GravityScale
    {
        get => physicsStateHolder.GravityScale;
        set => physicsStateHolder.GravityScale = value;
    }

    #region monobehaviour methods

    protected override void Awake()
    {
        base.Awake();
        r_UseGravity = UseGravity;
        r_GravityScale = GravityScale;
        r_UseTerminalVelocity = UseTerminalVelocity;
        r_TerminalVelocity = TerminalVelocity;
        EHGameInstance.Instance.PhysicsManager.AddPhysicsComponent(this);
        AssociatedActor.OnActorEnabled += OnActorEnable;
    }

    private void OnActorEnable(bool IsEnabled)
    {
        if (IsEnabled)
        {
            EHGameInstance.Instance.PhysicsManager.AddPhysicsComponent(this);
        }
        else
        {
            EHGameInstance.Instance.PhysicsManager.RemovePhysicsComponent(this);
        }
    }
    #endregion monobehaviour methods

    private void UpdateVelocityFromGravity()
    {
        if (!r_UseGravity) return;

        FVector2 updatedVelocity = r_Velocity;
        updatedVelocity.Y -= r_GravityScale * GravityConst * ActorDeltaTime;
        if (r_UseTerminalVelocity)
        {
            updatedVelocity.Y = Mathf.Max(updatedVelocity.Y, -r_TerminalVelocity);
        }
        r_Velocity = updatedVelocity;
    }

    private void UpdatePositionFromVelocity()
    {
        SetActorPosition(GetActorPosition() + (r_Velocity * ActorDeltaTime));
    }

    #region override methods
    public void UpdatePhysics()
    {
        UpdateVelocityFromGravity();
        UpdatePositionFromVelocity();
    }
    
    public void WriteState(EHStateWriter Writer)
    {
        Writer.Write(physicsStateHolder.Velocity, "Velocity");
        // UseGravity is also written by animation curves, which write the serialized field directly
        Writer.Write(UseGravity, "UseGravity");
        Writer.Write(physicsStateHolder.GravityScale, "GravityScale");
        Writer.Write(physicsStateHolder.UseTerminalVelocity, "UseTerminalVelocity");
        Writer.Write(physicsStateHolder.TerminalVelocity, "TerminalVelocity");
    }

    public void ReadState(EHStateReader Reader)
    {
        physicsStateHolder.Velocity = Reader.ReadVector2();
        UseGravity = Reader.ReadBool();
        physicsStateHolder.UseGravity = UseGravity;
        physicsStateHolder.GravityScale = Reader.ReadFloat();
        physicsStateHolder.UseTerminalVelocity = Reader.ReadBool();
        physicsStateHolder.TerminalVelocity = Reader.ReadFloat();
    }
    #endregion override methods
}

}
