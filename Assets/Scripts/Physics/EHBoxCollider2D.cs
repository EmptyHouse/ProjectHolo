using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHBoxCollider2D : MonoBehaviour, ISerializable
{
    public enum EColliderType
    {
        Static,
        Physics,
    }

    [System.Serializable]
    public class BoxColliderState : EHStateHolder
    {
        [HideInInspector]
        public FRect2D BoxRect;
        [HideInInspector]
        public FRect2D PreviousRect;
    }
    [SerializeField]
    private BoxColliderState boxColliderState = new BoxColliderState();

    public FRect2D BoxRect { get { return boxColliderState.BoxRect; } set { boxColliderState.BoxRect = value; }}
    public FRect2D PreviousRect { get { return boxColliderState.PreviousRect; } set { boxColliderState.PreviousRect = value; } }
    // NOTE: This needs to be saved and loaded to our StateHolder
    public EHVector2 ColliderSize = EHVector2.One;
    public EHVector2 ColliderPosition = EHVector2.Zero;
    [Tooltip("If this is marked as a character collider, the origin will be found at the base of the collider")]
    public bool IsCharacterCollider;
    public EColliderType ColliderType;
    private FRect2D PhysicsSweepRect;
    public EHPhysics2D CachedPhysics { get; private set; }
    #region monobehaviour methods
    private void Awake()
    {
        UpdateColliderSize();
        PreviousRect = BoxRect;
        CachedPhysics = GetComponent<EHPhysics2D>();
    }

    private void OnDrawGizmos()
    {
        DebugDrawBox2D();
    }

    private void OnValidate()
    {
        if (GetComponent<EHPhysics2D>())
        {
            ColliderType = EColliderType.Physics;
        }
        else
        {
            ColliderType = EColliderType.Static;
        }
    }
    #endregion monobehaviour methods

    public void UpdateColliderSize()
    {
        PreviousRect = BoxRect;
        EHVector2 OriginPoint = transform.position;
        OriginPoint += ColliderPosition;
        //NOTE: This is a hack. You will have to change the sprite holder for this soon
        EHVector2 UpdatedColliderSize = new EHVector2(Mathf.Abs(transform.localScale.x), transform.localScale.y);
        UpdatedColliderSize *= ColliderSize;
        
        if (!IsCharacterCollider)
        {
            OriginPoint.Y -= UpdatedColliderSize.Y / 2f;
        }
        OriginPoint.X -= UpdatedColliderSize.X / 2f;
        FRect2D UpdateColliderRect = new FRect2D()
        {
            RectPosition = OriginPoint,
            RectSize = UpdatedColliderSize,
        };
        BoxRect = UpdateColliderRect;
        EHVector2 MinBounds = new EHVector2(Mathf.Min(PreviousRect.MinBounds.X, BoxRect.MinBounds.X), Mathf.Min(PreviousRect.MinBounds.Y, BoxRect.MinBounds.Y));
        EHVector2 MaxBounds = new EHVector2(Mathf.Max(PreviousRect.MaxBounds.X, BoxRect.MaxBounds.X), Mathf.Max(PreviousRect.MaxBounds.Y, BoxRect.MaxBounds.Y));
        PhysicsSweepRect = new FRect2D()
        {
            RectPosition = MinBounds,
            RectSize = MaxBounds - MinBounds,
        };
    }

    public bool IsIntersetingCollider(EHBoxCollider2D OtherCollider)
    {
        return OtherCollider.PhysicsSweepRect.IsOverlappingRect(this.PhysicsSweepRect);
    }

    #region override methods
    public EHStateHolder SaveStateHolder()
    {
        return boxColliderState;
    }

    public void LoadStateHolder(EHStateHolder ReloadState)
    {
        boxColliderState = (BoxColliderState)ReloadState;
    }
    #endregion override methods

    #region Debug Methods
    public void DebugDrawBox2D()
    {
        if (!Application.isPlaying)
        {
            UpdateColliderSize();
        }
        Color DebugDrawColor = Color.green;
        EHDebug.DebugDrawBox2D(PhysicsSweepRect, Color.red, false);
        EHDebug.DebugDrawBox2D(BoxRect, DebugDrawColor, false);
    }
    #endregion Debug Methods
}
