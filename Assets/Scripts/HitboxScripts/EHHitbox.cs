using UnityEngine;
using EmptyHouseGames.ProjectHolo;
using EmptyHouseGames.Training;
using UnityEngine.Events;

public class EHHitbox : MonoBehaviour, ISerializable
{
    #region enums
    public enum EHitboxType
    {
        Hitbox,
        Hurtbox,
        Size,
    }
    #endregion enums

    public UnityAction<bool> OnHitboxEnabled;
    
    [System.Serializable]
    private class EHHitboxState : EHStateHolder
    {
        [HideInInspector]
        public FRect2D HitboxRect;
        // Potentially may optimize these to the base object instead of constantly saving the state. (At this point this isn't being changed at any point)
        public FVector2 HitboxPosition = Vector2.zero;
        public FVector2 HitboxSize = Vector2.one;
    }

    [SerializeField]
    private EHHitboxState HitboxState = new EHHitboxState();
    
    [Tooltip("Indicates the type of hitbox we are using. This should not change after at runtime")]
    [SerializeField]
    private EHitboxType hitboxType;
    public EHitboxType HitboxType => hitboxType;
    private Transform CachedParentTransform;
    public EHHitboxComponent CachedHitboxComponent { get; private set; }

    // State referenced variables
    private FRect2D HitboxRect
    {
        get => HitboxState.HitboxRect;
        set => HitboxState.HitboxRect = value;
    }

    private FVector2 HitboxPosition 
    { 
        get => HitboxState.HitboxPosition;
        set => HitboxState.HitboxPosition = value;
    }
    private FVector2 HitboxSize 
    {  
        get => HitboxState.HitboxSize;
        set => HitboxState.HitboxSize = value;
    }

    #region monobehaviour method
    private void Awake()
    {
        CachedHitboxComponent = GetComponentInParent<EHHitboxComponent>();
        
        // Initialize hitboxes for training mode
        InitializeHitboxesForTraining();
    }

    private void OnDrawGizmos()
    {
        DebugDrawHitbox();
    }

    protected void OnEnable()
    {
        if (CachedHitboxComponent != null)
        {
            CachedHitboxComponent.AddHitbox(this);
        }
        OnHitboxEnabled?.Invoke(true);
    }

    private void OnDisable()
    {
        if (CachedHitboxComponent != null)
        {
            CachedHitboxComponent.RemoveHitbox(this);
        }

        OnHitboxEnabled?.Invoke(false);
    }
    #endregion monobehaviour methods
    public void UpdateHitbox()
    {
        FVector2 OriginPoint = transform.position;
        OriginPoint += HitboxPosition;
        FVector2 HitboxSize = Vector3.Scale(transform.localScale, transform != transform.root ? transform.root.localScale : Vector3.one);
        HitboxSize *= this.HitboxSize;
        FRect2D UpdatedHitboxRect = new FRect2D();
        UpdatedHitboxRect.RectPosition = OriginPoint - HitboxSize / 2f;
        UpdatedHitboxRect.RectSize = HitboxSize;
        HitboxRect = UpdatedHitboxRect;
    }

    public bool IsHitboxOverlapping(EHHitbox OtherHitbox)
    {
        if (OtherHitbox == null)
        {
            Debug.LogWarning("Other Hitbox Is Null");
            return false;
        }
        return OtherHitbox.HitboxRect.IsOverlappingRect(HitboxRect);
    }

    public FVector2 GetOverlappingPoint(EHHitbox OtherHitbox)
    {
        return FRect2D.GetOverlappingRect(HitboxRect, OtherHitbox.HitboxRect).GetCenterPoint();
    }

    #region override methods
    public EHStateHolder SaveStateHolder()
    {
        return HitboxState;
    }

    public void LoadStateHolder(EHStateHolder ReloadState)
    {
        if (ReloadState == null) return;
        HitboxState = (EHHitboxState)ReloadState;
    }

    public void SetAssociatedHitboxComponent(EHHitboxComponent HitboxComponent)
    {
        this.CachedHitboxComponent = HitboxComponent;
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
    
    #region training hitboxes
    
    private void InitializeHitboxesForTraining()
    {
        if (!(EHGameInstance.Instance.GameMode is EHTrainingGameMode))
        {
            return;
        }

        EHTrainingGameMode TrainingGameMode = (EHTrainingGameMode)EHGameInstance.Instance.GameMode;
        EHTrainingHitbox TrainingHitbox = Instantiate(TrainingGameMode.GetTrainingHitboxSprite(), transform.parent);
        TrainingHitbox.InitializeTrainingHitbox(this);
    }
    #endregion
}

