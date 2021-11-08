using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHPhysics2D : MonoBehaviour, ISerializable
{
    [System.Serializable]
    private class PhysicsStateHolder : EHStateHolder
    {
        [HideInInspector]
        public EHVector2 Velocity;
        [HideInInspector]
        public EHVector2 Position;
        public float GravityScale = 1;
    }

    #region const values
    public const float GravityConst = 9.8f;
    #endregion
    private PhysicsStateHolder physicsStateHolder = new PhysicsStateHolder();
    public EHVector2 Velocity { get { return physicsStateHolder.Velocity; } set { physicsStateHolder.Velocity = value; } }
    public bool bUseTerminalVeloity = false;
    public float TerminalVelocity = 10;
    [Tooltip("The Scale at which we will apply gravity to our character")]
    public float GravityScale = 1;
    public EHVector2 Position { get { return physicsStateHolder.Position; } private set { physicsStateHolder.Position = value; transform.position = value; } }

    #region monobehaviour methods
    private void Awake()
    {
        Position = transform.position;
    }
    #endregion monobehaviour methods

    private void UpdateVelocityFromGravity()
    {
        EHVector2 updatedVelocity = Velocity;
        updatedVelocity.Y -= GravityScale * GravityConst * EHTime.DeltaTime;
        if (bUseTerminalVeloity)
        {
            updatedVelocity.Y = Mathf.Max(updatedVelocity.Y, -TerminalVelocity);
        }
        Velocity = updatedVelocity;
    }

    private void UpdatePositionFromVelocity()
    {
        Position = Position + (Velocity * EHTime.DeltaTime);
    }

    // This functions should only be used in the physics manager.
    public void SetPosition(EHVector2 UpdatedPosition)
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
        physicsStateHolder = (PhysicsStateHolder)ReloadState;
        transform.position = physicsStateHolder.Position;
    }
    #endregion override methods
}
