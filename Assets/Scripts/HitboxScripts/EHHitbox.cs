using UnityEngine;
using EmptyHouseGames.ProjectHolo;
using EmptyHouseGames.Training;
using UnityEngine.Events;

public class EHHitbox : MonoBehaviour
{
    #region enums
    public enum EHitboxType
    {
        Hitbox,
        Hurtbox,
        Size,
    }
    #endregion enums

    public UnityAction<bool> OnHitboxEnabled; // Only used for training does not need to be serialized
    [Tooltip("Indicates the type of hitbox we are using. This should not change after at runtime")]
    [SerializeField] private EHitboxType hitboxType;
    public EHitboxType HitboxType => hitboxType;
    private Transform CachedParentTransform;
    public EHHitboxComponent CachedHitboxComponent { get; private set; }

    private FRect2D HitboxRect;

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
        FVector2 HitboxSize = Vector3.Scale(transform.localScale, transform != transform.root ? transform.root.localScale : Vector3.one);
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

    #region debugging
    private readonly Color HITBOX_COLOR = new Color(1, 0, 0);
    private readonly Color HURTBOX_COLOR = new Color(0, 0, 1);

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

