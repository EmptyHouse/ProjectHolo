using System;
using UnityEngine;
using EmptyHouseGames.ProjectHolo.CharacterComponent;
using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.Network;
using EmptyHouseGames.ProjectHolo.Training;
using UnityEngine.Serialization;

namespace EmptyHouseGames.ProjectHolo.Physics
{
    public enum EWallCollision : int
    {
        None = 0,
        WallLeft = -1,
        WallRight = 1,
    }

    /// <summary>
    /// Box collider object that is specifically to be used for our Character in game. If we want a more generic collider we will
    /// have to create a parent object and move base logic there in the future
    /// </summary>
    public class EHBoxCollider2D : EHActorComponent, ISerializable, IEHAnimatedFields
    {
        public enum EColliderType
        {
            Static,
            Physics,
        }

        [System.Serializable]
        protected class EHBoxColliderState
        {
            [HideInInspector]
            public FRect2D BoxRect;
            [HideInInspector]
            public FRect2D PreviousRect;

            public EWallCollision WallCollisionState;
            [FormerlySerializedAs("r_WallCollisionFrame")] public int WallCollisionFrame;
            public bool IsColliderEnabled;
            // AnimLayer at the end of the previous physics tick. The physics manager compares it with AnimLayer to
            // detect layer changes
            public int PreviousAnimLayer;
        }

        private EHBoxColliderState BoxColliderStateHolder = new EHBoxColliderState();
        
        public FRect2D r_BoxRect 
        { 
            get => BoxColliderStateHolder.BoxRect;
            private set => BoxColliderStateHolder.BoxRect = value;
        }
        
        private FRect2D r_PreviousRect 
        {
            get => BoxColliderStateHolder.PreviousRect;
            set => BoxColliderStateHolder.PreviousRect = value;
        }
        public int PreviousAnimLayer
        {
            get => BoxColliderStateHolder.PreviousAnimLayer;
            set => BoxColliderStateHolder.PreviousAnimLayer = value;
        }
        
        [Tooltip("Defines the layer of our collider. Can be controlled by our animator")]
        public int AnimLayer;

        public EWallCollision r_WallCollisionState
        {
            get => BoxColliderStateHolder.WallCollisionState;
            private set => BoxColliderStateHolder.WallCollisionState = value;
        }

        public int r_WallCollisionFrame
        {
            get => BoxColliderStateHolder.WallCollisionFrame;
            set => BoxColliderStateHolder.WallCollisionFrame = value;
        }
        
        private bool r_IsColliderEnabled
        {
            get => BoxColliderStateHolder.IsColliderEnabled;
            set => BoxColliderStateHolder.IsColliderEnabled = value;
        }
        // NOTE: This needs to be saved and loaded to our StateHolder
        public FVector2 ColliderSize = FVector2.One;
        public FVector2 ColliderPosition = FVector2.Zero;

        #region animated fields
        private static readonly int ColliderSizeXHash = Animator.StringToHash("ColliderSize.X");
        private static readonly int ColliderSizeYHash = Animator.StringToHash("ColliderSize.Y");
        private static readonly int AnimLayerHash = Animator.StringToHash(nameof(AnimLayer));

        public bool SetAnimatedField(int FieldHash, float Value)
        {
            if (FieldHash == ColliderSizeXHash) ColliderSize.X = Value;
            else if (FieldHash == ColliderSizeYHash) ColliderSize.Y = Value;
            else if (FieldHash == AnimLayerHash) AnimLayer = Mathf.RoundToInt(Value);
            else return false;
            return true;
        }

        public bool TryGetAnimatedField(int FieldHash, out float Value)
        {
            if (FieldHash == ColliderSizeXHash) Value = ColliderSize.X;
            else if (FieldHash == ColliderSizeYHash) Value = ColliderSize.Y;
            else if (FieldHash == AnimLayerHash) Value = AnimLayer;
            else
            {
                Value = 0f;
                return false;
            }
            return true;
        }
        #endregion animated fields
        [Tooltip("If this is marked as a character collider, the origin will be found at the base of the collider")]
        public bool IsCharacterCollider;
        public EColliderType ColliderType;
        private FRect2D PhysicsSweepRect;
        public EHPhysics2D CachedPhysics { get; private set; }
        public bool IgnoreWallCollision;

        

        #region monobehaviour methods
        protected override void Awake()
        {
            base.Awake();
            UpdateColliderSize();
            r_PreviousRect = r_BoxRect;
            CachedPhysics = GetComponent<EHPhysics2D>();
            InitializeColliderForTrainingMode();
            SetColliderActive(true);
        }

        public void SetColliderActive(bool IsEnabled)
        {
            if (IsEnabled == r_IsColliderEnabled) return;
            r_IsColliderEnabled = IsEnabled;
            if (IsEnabled) EHGameInstance.Instance.PhysicsManager.AddColliderComponent(this);
            else EHGameInstance.Instance.PhysicsManager.RemoveColliderComponent(this);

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
            r_PreviousRect = r_BoxRect;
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
            r_BoxRect = UpdateColliderRect;
            FVector2 MinBounds = new FVector2(Mathf.Min(r_PreviousRect.MinBounds.X + .01f, r_BoxRect.MinBounds.X), Mathf.Min(r_PreviousRect.MinBounds.Y, r_BoxRect.MinBounds.Y));
            FVector2 MaxBounds = new FVector2(Mathf.Max(r_PreviousRect.MaxBounds.X - .01f, r_BoxRect.MaxBounds.X), Mathf.Max(r_PreviousRect.MaxBounds.Y, r_BoxRect.MaxBounds.Y));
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

        // Set the wall collision state of our collider
        public void SetWallCollisionState(EWallCollision WallCollisionState)
        {
            if (WallCollisionState == r_WallCollisionState) return;
            r_WallCollisionState = WallCollisionState;
            
            r_WallCollisionFrame = WallCollisionState == EWallCollision.None ? 
                Int32.MaxValue : EHGameInstance.Instance.GameState.r_CurrentFrame;
        }

        public FVector2 GetCenterPosition()
        {
            return r_BoxRect.GetCenterPoint();
        }

        #region override methods

        public void PushColliderHorizontally(EHBoxCollider2D OtherCollider, EWallCollision ForcedCollisionPush = EWallCollision.None)
        {
            float Offset = 0;
            FVector2 MidPointOther = (OtherCollider.r_BoxRect.MaxBounds + OtherCollider.r_BoxRect.MinBounds) / 2f;
            FVector2 MidPointThis = (r_BoxRect.MinBounds + r_BoxRect.MaxBounds) / 2f;
            if (ForcedCollisionPush == EWallCollision.None)
            {
                if (MidPointOther.X < MidPointThis.X)
                {
                    Offset = r_BoxRect.MinBounds.X - OtherCollider.r_BoxRect.MaxBounds.X;
                }
                else
                {
                    Offset = r_BoxRect.MaxBounds.X - OtherCollider.r_BoxRect.MinBounds.X;
                }
            }
            else if (ForcedCollisionPush == EWallCollision.WallLeft)
            {
                Offset = r_BoxRect.MaxBounds.X - OtherCollider.r_BoxRect.MinBounds.X;
            }
            else
            {
                Offset = r_BoxRect.MinBounds.X - OtherCollider.r_BoxRect.MaxBounds.X;
            }
            
            if (Offset != 0f)
            {
                OtherCollider.SetActorPosition(OtherCollider.GetActorPosition() + FVector2.Right * Offset);
            }
        }
        
        public void WriteState(EHStateWriter Writer)
        {
            Writer.Write(BoxColliderStateHolder.BoxRect, "BoxRect");
            Writer.Write(BoxColliderStateHolder.PreviousRect, "PreviousRect");
            Writer.Write((int)BoxColliderStateHolder.WallCollisionState, "WallCollisionState");
            Writer.Write(BoxColliderStateHolder.WallCollisionFrame, "WallCollisionFrame");
            Writer.Write(BoxColliderStateHolder.IsColliderEnabled, "IsColliderEnabled");
            Writer.Write(BoxColliderStateHolder.PreviousAnimLayer, "PreviousAnimLayer");
        }

        public void ReadState(EHStateReader Reader)
        {
            BoxColliderStateHolder.BoxRect = Reader.ReadRect();
            BoxColliderStateHolder.PreviousRect = Reader.ReadRect();
            BoxColliderStateHolder.WallCollisionState = (EWallCollision)Reader.ReadInt();
            BoxColliderStateHolder.WallCollisionFrame = Reader.ReadInt();
            BoxColliderStateHolder.IsColliderEnabled = Reader.ReadBool();
            BoxColliderStateHolder.PreviousAnimLayer = Reader.ReadInt();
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
            EHDebug.DebugDrawBox2D(r_BoxRect, DebugDrawColor, false);
        }
        #endregion Debug Methods
        
        #region training mode

        private void InitializeColliderForTrainingMode()
        {
            if (!(EHGameInstance.Instance.GameMode is EHTrainingGameMode))
            {
                return;
            }

            EHTrainingGameMode TrainingGameMode = (EHTrainingGameMode) EHGameInstance.Instance.GameMode;
            EHTrainingCollider2D TrainingCollider = Instantiate(TrainingGameMode.GetTrainingColliderSprite(), transform);
            TrainingCollider.InitializeTrainingCollider(this);
            EHGameUserSettings Settings = EHGameInstance.Instance.GetGameUserSettings();
            bool ShouldShowHitboxes = Settings.GetShowTrainingHitboxes();
            TrainingCollider.gameObject.SetActive(ShouldShowHitboxes);

        }
        #endregion
    }
}

