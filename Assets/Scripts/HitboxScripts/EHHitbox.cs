using UnityEngine;
using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.Training;
using EmptyHouseGames.ProjectHolo.Training;
using UnityEngine.Events;

namespace EmptyHouseGames.ProjectHolo.Hitbox
{
    public class EHHitbox : MonoBehaviour
    {
        #region enums
        public enum EHitboxType
        {
            Hitbox,     // Checks for both hitboxes and hurtboxes
            Hurtbox,    // Checks for Hitboxes only...
            Grabbox,    // This will specifically check for the opponent's collider... 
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

        public bool IsGrabboxOverlappingCollider(EHHitboxComponent OtherHitboxComponent)
        {
            // We will only interact with other player characters
            EHPlayableCharacter OtherCharacter = OtherHitboxComponent.GetAssociatedActor() as EHPlayableCharacter;
            if (!OtherCharacter) return false;
            bool isOverlappingRect = OtherCharacter.BoxCollider2D.r_BoxRect.IsOverlappingRect(HitboxRect);
            if (!isOverlappingRect) return false;
            // if there are no active hurtboxes we will count this as invincible
            return OtherHitboxComponent.GetActiveHitboxCountByType(EHitboxType.Hurtbox) > 0;
        }

        public FVector2 GetOverlappingPoint(EHHitbox OtherHitbox)
        {
            return FRect2D.GetOverlappingRect(HitboxRect, OtherHitbox.HitboxRect).GetCenterPoint();
        }

        #region debugging
        private readonly Color HITBOX_COLOR = new Color(1, 0, 0);
        private readonly Color HURTBOX_COLOR = new Color(0, 0, 1);
        private readonly Color GRABBOX_COLOR = new Color(1, 0, 1);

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
                case EHitboxType.Grabbox:
                    DebugDrawColor = GRABBOX_COLOR;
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

            EHTrainingGameMode TrainingGameMode = (EHTrainingGameMode) EHGameInstance.Instance.GameMode;
            EHTrainingHitbox TrainingHitbox = Instantiate(TrainingGameMode.GetTrainingHitboxSprite(), transform.parent);
            TrainingHitbox.InitializeTrainingHitbox(this);
        }
        #endregion
    }
}