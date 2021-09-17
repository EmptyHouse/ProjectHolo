using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHHitbox : MonoBehaviour
{
    public enum EHitboxType
    {
        Hitbox,
        Hurtbox,
    }
    public Vector2 HitboxPosition = Vector2.zero;
    public Vector2 HitboxSize = Vector2.one;

    private FRect2D HitboxRect;

    [Tooltip("Indicates the type of hitbox we are using")]
    public EHitboxType HitboxType;
    public EHHitboxComponent HitboxComponent { get; private set; }
    
    private Transform ParentTransform;
    private HashSet<EHHitbox> OverlappingHitboxes = new HashSet<EHHitbox>();

    #region monobehaviour methods
    private void Start()
    {
        EHMainGameOverseer.Instance.HitboxManager.AddHitbox(this);
    }

    private void OnDestroy()
    {
        if (EHMainGameOverseer.Instance != null)
        {
            EHMainGameOverseer.Instance.HitboxManager.RemoveHitbox(this);
        }
    }

    private void OnDrawGizmos()
    {
        DebugDrawHitbox();
    }
    #endregion monobehaviour methods
    public void UpdateHitbox()
    {
        Vector2 OriginPoint = transform.position;
        OriginPoint += HitboxPosition;
        Vector2 HitboxSize = Vector3.Scale(transform.localScale, transform != transform.root ? transform.root.localScale : Vector3.one);
        HitboxSize *= this.HitboxSize;
        
        HitboxRect.RectPosition = OriginPoint - HitboxSize / 2f;
        HitboxRect.RectSize = HitboxSize;
    }

    public bool IsHitboxOverlapping(EHHitbox OtherHitbox)
    {
        if (OtherHitbox == null) return false;
        return OtherHitbox.HitboxRect.IsOverlappingRect(ref HitboxRect);
    }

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
