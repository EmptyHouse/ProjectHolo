using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHPhysics2D : MonoBehaviour, ITickable
{
    #region const values
    public const int GravityConst = 980;
    #endregion
    public Vector2Int Velocity { get { return CachedVelocity; } set { CachedVelocity = value; } }
    private Vector2Int CachedVelocity;
    public bool bUseTerminalVeloity = false;
    public int TerminalVelocity = 1000000;
    [Tooltip("The Scale at which we will apply gravity to our character")]
    public float GravityScale = 1;
    private EHActor AssociatedActor;

    private void Awake()
    {
        AssociatedActor = GetComponent<EHActor>();
    }

    private void Update()
    {
        Tick(new EHPlayerInput());
    }

    public void Tick(EHPlayerInput PlayerInput)
    {
        UpdateVelocityFromGravity();
        UpdatePositionFromVelocity();
    }

    private void UpdateVelocityFromGravity()
    {
        CachedVelocity.y -= (int)(GravityScale * GravityConst);
        if (bUseTerminalVeloity)
        {
            CachedVelocity.y = Mathf.Max(CachedVelocity.y, -TerminalVelocity);
        }
    }

    private void UpdatePositionFromVelocity()
    {
        AssociatedActor.Position += CachedVelocity;
    }
}
