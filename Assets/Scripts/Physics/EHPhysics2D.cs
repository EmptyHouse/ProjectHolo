using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using EmptyHouseGames.ProjectHolo;

public class EHPhysics2D : EHBaseActorComponent, ISerializable
{
    #region const values
    public const float GravityConst = 9.8f;
    #endregion

    [System.Serializable]
    private class EHPhysicsState : EHStateHolder
    {
        [HideInInspector]
        public FVector2 Velocity;
        [HideInInspector]
        public FVector2 Position;
        public float GravityScale = 1;
    }
    private EHPhysicsState physicsStateHolder = new EHPhysicsState();

    public FVector2 Velocity { get { return physicsStateHolder.Velocity; } set { physicsStateHolder.Velocity = value; } }
    [Tooltip("Toggles whether or not we want to limit the fall speed of our character. If set to false, our character will continuously increase volume until they touch the ground")]
    public bool bUseTerminalVeloity = false;
    [Tooltip("The maximum fall velocity our character can reach before we cap out")]
    public float TerminalVelocity = 10;
    [Tooltip("The Scale at which we will apply gravity to our character")]
    public float GravityScale = 1;

    public FVector2 Position { get { return physicsStateHolder.Position; } private set { physicsStateHolder.Position = value; transform.position = value; } }



    #region monobehaviour methods
    protected override void Awake()
    {
        base.Awake();
        Position = transform.position;
    }

    private void OnEnable()
    {
        if (EHGameInstance.Instance)
        {
            EHGameInstance.Instance.PhysicsManager.AddPhysicsComponent(this);
        }
    }

    private void OnDisable()
    {
        if (EHGameInstance.Instance)
        {
            EHGameInstance.Instance.PhysicsManager.RemovePhysicsComponent(this);
        }
    }
    #endregion monobehaviour methods

    private void UpdateVelocityFromGravity()
    {
        FVector2 updatedVelocity = Velocity;
        updatedVelocity.Y -= GravityScale * GravityConst * GetActorDeltaTime();
        if (bUseTerminalVeloity)
        {
            updatedVelocity.Y = Mathf.Max(updatedVelocity.Y, -TerminalVelocity);
        }
        Velocity = updatedVelocity;
    }

    private void UpdatePositionFromVelocity()
    {
        Position = Position + (Velocity * GetActorDeltaTime());
    }

    // This functions should only be used in the physics manager.
    public void SetPosition(FVector2 UpdatedPosition)
    {
        Position = UpdatedPosition;
    }

    #region override methods
    public void UpdatePhysics()
    {
        UpdateVelocityFromGravity();
        UpdatePositionFromVelocity();
    }
    public EHStateHolder SaveStateHolder()
    {
        return physicsStateHolder;
    }

    public void LoadStateHolder(EHStateHolder ReloadState)
    {
        physicsStateHolder = (EHPhysicsState)ReloadState;
        transform.position = physicsStateHolder.Position;
    }
    #endregion override methods
}
