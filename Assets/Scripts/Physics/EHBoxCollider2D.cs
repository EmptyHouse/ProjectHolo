using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHBoxCollider2D : MonoBehaviour
{
    [System.Serializable]
    private class BoxColliderState : EHStateHolder
    {
        [HideInInspector]
        public FRect2D BoxRect;
        [Tooltip("")]
        public EHVector2 ColliderSize = Vector2.one;
        public EHVector2 ColliderPosition;
    }
    [SerializeField]
    private BoxColliderState boxColliderState = new BoxColliderState();

    public FRect2D BoxRect { get { return boxColliderState.BoxRect; } set { boxColliderState.BoxRect = value; }}
    public EHVector2 ColliderSize { get { return boxColliderState.ColliderSize; } set { boxColliderState.ColliderSize = value; }}
    public EHVector2 ColliderPosition { get { return boxColliderState.ColliderPosition; } set { boxColliderState.ColliderPosition = value; }}
    public bool IsCharacterCollider;

    #region monobehaviour methods
    public void OnDrawGizmos()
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
        if (IsCharacterCollider)
        {
            OriginPoint += EHVector2.Up * ColliderSize.Y;
        }
        FRect2D UpdateColliderRect = new FRect2D()
        {
            RectPosition = OriginPoint,
            RectSize = UpdatedColliderSize,
        };
        BoxRect = UpdateColliderRect;
    }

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
