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
    }
    [SerializeField]
    private BoxColliderState boxColliderState = new BoxColliderState();

    public FRect2D BoxRect { get { return boxColliderState.BoxRect; } set { boxColliderState.BoxRect = value; }}
    // NOTE: This needs to be saved and loaded to our StateHolder
    public EHVector2 ColliderSize = EHVector2.One;
    public EHVector2 ColliderPosition = EHVector2.Zero;
    [Tooltip("If this is marked as a character collider, the origin will be found at the base of the collider")]
    public bool IsCharacterCollider;
    public EColliderType ColliderType;
    #region monobehaviour methods
    private void Awake()
    {
        UpdateColliderSize();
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
        EHVector2 OriginPoint = transform.position;
        OriginPoint += ColliderPosition;
        EHVector2 UpdatedColliderSize = transform.localScale;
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
    }

    #region override methods
    public EHStateHolder SaveStateHolder()
    {
        return boxColliderState;
    }

    public void LoadStateHolder(EHStateHolder ReloadState)
    {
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
        EHDebug.DebugDrawBox2D(BoxRect, DebugDrawColor, false);
    }
    #endregion Debug Methods
}
