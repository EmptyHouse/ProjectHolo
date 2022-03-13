using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using EmptyHouseGames.ProjectHolo;
using UnityEngine.Serialization;

public class EHBoxCollider2D : EHBaseActorComponent, ISerializable
{
    public enum EColliderType
    {
        Static,
        Physics,
    }

    [System.Serializable]
    public class EHBoxColliderState : EHStateHolder
    {
        [HideInInspector]
        public FRect2D BoxRect;
        [HideInInspector]
        public FRect2D PreviousRect;
    }
    
    private EHBoxColliderState BoxColliderStateHolder = new EHBoxColliderState();

    public FRect2D BoxRect 
    { 
        get => BoxColliderStateHolder.BoxRect;
        private set => BoxColliderStateHolder.BoxRect = value;
    }
    
    private FRect2D PreviousRect 
    {
        get => BoxColliderStateHolder.PreviousRect;
        set => BoxColliderStateHolder.PreviousRect = value;
    }
    // NOTE: This needs to be saved and loaded to our StateHolder
    public FVector2 ColliderSize = FVector2.One;
    public FVector2 ColliderPosition = FVector2.Zero;
    [Tooltip("If this is marked as a character collider, the origin will be found at the base of the collider")]
    public bool IsCharacterCollider;
    public EColliderType ColliderType;
    private FRect2D PhysicsSweepRect;
    public EHPhysics2D CachedPhysics { get; private set; }

    #region monobehaviour methods
    protected override void Awake()
    {
        base.Awake();
        UpdateColliderSize();
        PreviousRect = BoxRect;
        CachedPhysics = GetComponent<EHPhysics2D>();
    }

    private void OnEnable()
    {
        if (EHGameInstance.Instance)
        {
            EHGameInstance.Instance.PhysicsManager.AddColliderComponent(this);
        }
    }

    private void OnDisable()
    {
        if (EHGameInstance.Instance)
        {
            EHGameInstance.Instance.PhysicsManager.RemoveColliderComponent(this);
        }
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
        FVector2 OriginPoint = transform.position;
        OriginPoint += ColliderPosition;
        //NOTE: This is a hack. You will have to change the sprite holder for this soon
        FVector2 UpdatedColliderSize = new FVector2(Mathf.Abs(transform.localScale.x), transform.localScale.y);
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
        FVector2 MinBounds = new FVector2(Mathf.Min(PreviousRect.MinBounds.X + .01f, BoxRect.MinBounds.X), Mathf.Min(PreviousRect.MinBounds.Y, BoxRect.MinBounds.Y));
        FVector2 MaxBounds = new FVector2(Mathf.Max(PreviousRect.MaxBounds.X - .01f, BoxRect.MaxBounds.X), Mathf.Max(PreviousRect.MaxBounds.Y, BoxRect.MaxBounds.Y));
        PhysicsSweepRect = new FRect2D()
        {
            RectPosition = MinBounds,
            RectSize = MaxBounds - MinBounds,
        };
    }

    public bool IsIntersectingCollider(EHBoxCollider2D OtherCollider)
    {
        return OtherCollider.PhysicsSweepRect.IsOverlappingRect(this.PhysicsSweepRect);
    }

    #region override methods

    public void PushColliderHorizontally(EHBoxCollider2D OtherCollider)
    {
        float Offset = 0;
        FVector2 MidPointOther = (OtherCollider.BoxRect.MaxBounds + OtherCollider.BoxRect.MinBounds) / 2f;
        FVector2 MidPointThis = (BoxRect.MinBounds + BoxRect.MaxBounds) / 2f;
        if (MidPointOther.X < MidPointThis.X)
        {
            Offset = BoxRect.MinBounds.X - OtherCollider.BoxRect.MaxBounds.X;
        }
        else
        {
            Offset = BoxRect.MaxBounds.X - OtherCollider.BoxRect.MinBounds.X;
        }
        if (Offset != 0f)
        {
            OtherCollider.SetActorPosition(OtherCollider.GetActorPosition() + FVector2.Right * Offset);
        }
    }
    
    public EHStateHolder SaveStateHolder()
    {
        return BoxColliderStateHolder;
    }

    public void LoadStateHolder(EHStateHolder ReloadState)
    {
        BoxColliderStateHolder = (EHBoxColliderState)ReloadState;
    }
    #endregion override methods

    #region Debug Methods
    private void DebugDrawBox2D()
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
