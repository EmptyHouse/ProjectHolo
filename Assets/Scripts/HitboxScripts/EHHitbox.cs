using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHHitbox : MonoBehaviour, ISerializable
{
    [System.Serializable]
    private class HitboxStateHolder : EHStateHolder
    {
        [HideInInspector]
        public FRect2D HitboxRect;
        // Potentially may optimize these to the base object instead of constantly saving the state
        public EHVector2 HitboxPosition = Vector2.zero;
        public EHVector2 HitboxSize = Vector2.one;
    }

    public enum EHitboxType
    {
        Hitbox,
        Hurtbox,
    }

    [SerializeField]
    private HitboxStateHolder HitboxState = new HitboxStateHolder();
    
    [Tooltip("Indicates the type of hitbox we are using. This should not change after at runtime")]
    [SerializeField]
    private EHitboxType hitboxType;
    public EHitboxType HitboxType { get { return hitboxType; } }
    public EHHitboxComponent HitboxComponent { get; private set; }
    private Transform CachedParentTransform;

    // State referenced variables
    private FRect2D HitboxRect { get { return HitboxState.HitboxRect; } set { HitboxState.HitboxRect = value; } }
    private EHVector2 HitboxPosition { get { return HitboxState.HitboxPosition; } set { HitboxState.HitboxPosition = value; } }
    private EHVector2 HitboxSize {  get { return HitboxState.HitboxSize; } set { HitboxState.HitboxSize = value; } }

    #region monobehaviour method
    private void OnDrawGizmos()
    {
        DebugDrawHitbox();
    }
    #endregion monobehaviour methods
    public void UpdateHitbox()
    {
        EHVector2 OriginPoint = transform.position;
        OriginPoint += HitboxPosition;
        EHVector2 HitboxSize = Vector3.Scale(transform.localScale, transform != transform.root ? transform.root.localScale : Vector3.one);
        HitboxSize *= this.HitboxSize;
        FRect2D UpdatedHitboxRect = new FRect2D();
        UpdatedHitboxRect.RectPosition = OriginPoint - HitboxSize / 2f;
        UpdatedHitboxRect.RectSize = HitboxSize;
        HitboxRect = UpdatedHitboxRect;
    }

    public bool IsHitboxOverlapping(EHHitbox OtherHitbox)
    {
        if (OtherHitbox == null) return false;
        return OtherHitbox.HitboxRect.IsOverlappingRect(HitboxRect);
    }

    #region override methods
    public EHStateHolder SaveStateHolder()
    {
        return HitboxState;
    }

    public void LoadStateHolder(EHStateHolder StateHolder)
    {
        HitboxState = (HitboxStateHolder)StateHolder;
    }
    #endregion override methods

    #region debugging
    private readonly Color HITBOX_COLOR = new Color(1, 0, 0);
    private readonly Color HURTBOX_COLOR = new Color(0, 0, 1);
    private readonly Color OVERLAPPING_COLOR = new Color(1, 0, 1);

    private void DebugDrawHitbox()
    {
        if (!Application.isPlaying)
        {
            UpdateHitbox();
        }
        Color DebugDrawColor = Color.white;
        switch (HitboxType)
        {
            case EHitboxType.Hitbox:
                DebugDrawColor = HITBOX_COLOR;
                break;
            case EHitboxType.Hurtbox:
                DebugDrawColor = HURTBOX_COLOR;
                break;
        }
        EHDebug.DebugDrawBox2D(HitboxRect, DebugDrawColor, true);
    }
    #endregion debugging
}

