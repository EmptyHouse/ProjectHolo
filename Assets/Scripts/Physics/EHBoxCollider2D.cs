using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHBoxCollider2D : MonoBehaviour, ISerializable
{
    [System.Serializable]
    private class BoxColliderState : EHStateHolder
    {
        [HideInInspector]
        public FRect2D BoxRect;
        [Tooltip("The size of our collider")]
        public EHVector2 ColliderSize = Vector2.one;
        [Tooltip("The offset position of the box collider")]
        public EHVector2 ColliderPosition;
    }
    [SerializeField]
    private BoxColliderState boxColliderState = new BoxColliderState();

    public FRect2D BoxRect { get { return boxColliderState.BoxRect; } set { boxColliderState.BoxRect = value; }}
    public EHVector2 ColliderSize { get { return boxColliderState.ColliderSize; } set { boxColliderState.ColliderSize = value; }}
    public EHVector2 ColliderPosition { get { return boxColliderState.ColliderPosition; } set { boxColliderState.ColliderPosition = value; }}
    [Tooltip("If this is marked as a character collider, the origin will be found at the base of the collider")]
    public bool IsCharacterCollider;

    #region monobehaviour methods
    private void Awake()
    {
        UpdateColliderSize();
    }

    private void OnDrawGizmos()
    {
        DebugDrawBox2D();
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
