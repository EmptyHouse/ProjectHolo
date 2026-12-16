using EmptyHouseGames.ProjectHolo.Network;
using System.Collections.Generic;
using UnityEngine;

using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.Controllers;
using EmptyHouseGames.ProjectHolo.GameplayEffects;
using EmptyHouseGames.ProjectHolo.Managers;

namespace EmptyHouseGames.ProjectHolo.Camera
{
    public class EHFollowCamera : EHActor
    {
        protected class FollowCameraState : ActorStateHolder
        {
            public float ZoomValue;
            public FVector2 LocalCameraOffset;
            public bool IsEnabled;
        }

        [Tooltip("How much of the gap to the goal X the camera closes each frame (1 = snap). Applied once per sim tick, so it is deterministic")]
        [SerializeField, Range(0.0f, 1.0f), UnityEngine.Serialization.FormerlySerializedAs("CameraFollowSpeed")]
        private float HorizontalFollowSpeed = 1f;
        [Tooltip("X: offset added to the players' midpoint. Y: camera height above GroundHeight while nobody is above the deadzone")]
        [SerializeField] private FVector2 CameraOffset;
        [Header("Vertical tracking")]
        [Tooltip("World Y of the stage floor that the characters stand on")]
        [SerializeField] private float GroundHeight = 0f;
        [Tooltip("How high the highest character's feet can get above GroundHeight before the camera starts to rise. " +
                 "Keeps small hops from bobbing the camera; above it the camera rises one for one with that character")]
        [SerializeField, Min(0f)] private float VerticalDeadzone = 2.5f;
        [Tooltip("How much of the gap to the goal Y the camera closes each frame (1 = snap). Applied once per sim tick, so it is deterministic")]
        [SerializeField, Range(0.0f, 1.0f)] private float VerticalFollowSpeed = 0.2f;
        [Tooltip("Cap on the rise: the bottom of the view may sit at most this far above the lowest character's feet, " +
                 "so a grounded character stays at least partly in frame while the other is launched")]
        [SerializeField, Min(0f)] private float MaxViewBottomAboveLowest = 1f;
        [Tooltip("Highest world Y the top edge of the view may reach, so the camera never shows past the top of the stage backgrounds")]
        [SerializeField] private float MaxViewTop = 7.5f;
        private List<EHPlayableCharacter> CachedCharacterList = new List<EHPlayableCharacter>();
        [SerializeField] private List<UnityEngine.Camera> AssociatedCameras; 
        [SerializeField] private Transform cameraContainer;
        [SerializeField] private EHCameraShakeEffect DefaultCameraShakeEffect;
        private UnityEngine.Camera CachedMainCamera;
        private float DefaultOrthographicSize;
        
        private FollowCameraState followCameraState;
        public float r_ZoomValue
        {
            get => followCameraState.ZoomValue;
            set
            {
                followCameraState.ZoomValue = value;
                ApplyZoomToCameras();
            }
        }

        public bool r_IsEnabled
        {
            get => followCameraState.IsEnabled;
            set
            {
                followCameraState.IsEnabled = value;
                this.enabled = value;
            }
        }
        private float ZOffset;

        #region monobehaviour methods
        protected override void Awake()
        {
            base.Awake();
            followCameraState = (FollowCameraState)actorStateHolder;
            followCameraState.ZoomValue = 1;
            followCameraState.IsEnabled = true;
            
            CachedMainCamera = AssociatedCameras[0];
            DefaultOrthographicSize = CachedMainCamera.orthographicSize;
            ZOffset = transform.position.z;

            EHScreenAspect.OnScreenSizeChanged += ApplyZoomToCameras;
            ApplyZoomToCameras();
        }

        private void OnDestroy()
        {
            EHScreenAspect.OnScreenSizeChanged -= ApplyZoomToCameras;
        }

        public void Start()
        {
            foreach (EHBaseController Character in EHGameInstance.Instance.GameState.PlayerControllers)
            {
                CachedCharacterList.Add(Character.PossessedCharacter);
            }
        }
        #endregion monobehaviour methods

        // Display only: the saved zoom and the position math never include the screen's shape
        private void ApplyZoomToCameras()
        {
            float OrthographicSize = EHScreenAspect.FitOrthographicSize(DefaultOrthographicSize * r_ZoomValue);
            foreach (UnityEngine.Camera Cam in AssociatedCameras) Cam.orthographicSize = OrthographicSize;
        }

        #region override methods

        protected override SceneComponentState InitializeActorStateHolder()
        {
            return new FollowCameraState();
        }

        // Since our camera will be ticked after everything else has completed, we will not set it as ITickable.
        // Instead we will manualy tick the camera in the GameMode.
        public void TickCamera()
        {
            UpdatePosition();
        }

        /// <summary>
        /// X frames both players: the midpoint of the leftmost and rightmost character (the physics max-distance rule
        /// keeps them within one view width), clamped to the stage. Y follows the highest character: the camera sits
        /// at GroundHeight + CameraOffset.Y until that character's feet pass VerticalDeadzone, then rises with them,
        /// capped so the view's bottom stays within MaxViewBottomAboveLowest of the lowest character's feet,
        /// and never so high that the top of the view passes MaxViewTop.
        /// Runs once per sim tick from the game mode and reads only sim state, so it is rollback safe
        /// </summary>
        private void UpdatePosition()
        {
            if (CachedCharacterList.Count == 0)
            {
                return;
            }
            float MinX = float.MaxValue;
            float MaxX = float.MinValue;
            float HighestY = float.MinValue;
            float LowestY = float.MaxValue;
            foreach (EHPlayableCharacter Character in CachedCharacterList)
            {
                FVector2 CharacterPosition = Character.r_Position;
                MinX = Mathf.Min(MinX, CharacterPosition.X);
                MaxX = Mathf.Max(MaxX, CharacterPosition.X);
                HighestY = Mathf.Max(HighestY, CharacterPosition.Y);
                LowestY = Mathf.Min(LowestY, CharacterPosition.Y);
            }

            float GoalX = (MinX + MaxX) * 0.5f + CameraOffset.X;
            float HeightAboveDeadzone = Mathf.Max(0f, HighestY - GroundHeight - VerticalDeadzone);
            float GoalY = GroundHeight + CameraOffset.Y + HeightAboveDeadzone;
            // Don't let the view's bottom edge climb more than MaxViewBottomAboveLowest over the lowest character's feet
            float HalfViewHeight = DefaultOrthographicSize * r_ZoomValue;
            GoalY = Mathf.Min(GoalY, LowestY + MaxViewBottomAboveLowest + HalfViewHeight);
            GoalY = Mathf.Min(GoalY, MaxViewTop - HalfViewHeight);

            float NewX = Mathf.Lerp(r_Position.X, GoalX, HorizontalFollowSpeed);
            float NewY = Mathf.Lerp(r_Position.Y, GoalY, VerticalFollowSpeed);
            // GoalY already respects MaxViewTop, but the camera may start this tick above it at the current zoom
            // (a supa leaves it zoomed in high up, then the zoom snaps back out), so cap the result too.
            // The bottom is left alone: the follow camera never goes below its resting height on its own
            float ViewHalfWidth = HalfViewHeight * ReferenceAspect;
            r_Position = new FVector2(ClampToWorld(NewX, ViewHalfWidth), Mathf.Min(NewY, MaxViewTop - HalfViewHeight));
        }

        // Aspect used to work out how wide the view is. A fixed value rather than the screen's, because the camera's
        // position is rollback state and has to be the same on both machines
        private const float ReferenceAspect = 16f / 9f;

        /// <summary>
        /// Lowest world Y the bottom edge of the view may reach when something other than the follow logic places
        /// the camera: the bottom of the view at the camera's resting height and normal zoom, which every stage
        /// already shows
        /// </summary>
        private float MinViewBottom => GroundHeight + CameraOffset.Y - DefaultOrthographicSize;

        /// <summary>
        /// Moves a camera centre so that the view at the given zoom stays inside the stage: between the stage bounds
        /// left and right, no lower than MinViewBottom and no higher than MaxViewTop. On an axis where the view is
        /// bigger than that space it is centred on it instead. For code that places the camera itself, such as the
        /// supa zoom. Uses the fixed ReferenceAspect, never the screen's, so the result is the same on every machine
        /// </summary>
        public FVector2 ClampViewToStage(FVector2 Centre, float Zoom)
        {
            float ViewHalfHeight = DefaultOrthographicSize * Zoom;
            float X = ClampToWorld(Centre.X, ViewHalfHeight * ReferenceAspect);
            float Y = ClampCentre(Centre.Y, MinViewBottom + ViewHalfHeight, MaxViewTop - ViewHalfHeight);
            return new FVector2(X, Y);
        }

        /// <summary>
        /// Keeps the view inside the stage bounds horizontally. Characters can stand right at the stage bound, so
        /// without this the camera would show past the end of the world
        /// </summary>
        private float ClampToWorld(float CameraX, float ViewHalfWidth)
        {
            if (!(EHGameInstance.Instance.GameMode is EHLocalGameMode LocalGameMode) || !LocalGameMode.GameWorldSettings)
            {
                return CameraX;
            }
            return ClampCentre(CameraX,
                LocalGameMode.GameWorldSettings.MinBounds + ViewHalfWidth,
                LocalGameMode.GameWorldSettings.MaxBounds - ViewHalfWidth);
        }

        /// <summary>
        /// Clamps a centre between two limits, or returns their midpoint when the view is too big for them to overlap
        /// </summary>
        private static float ClampCentre(float Value, float Min, float Max)
        {
            return Min > Max ? (Min + Max) * 0.5f : Mathf.Clamp(Value, Min, Max);
        }

        protected override System.Type SavedStateType => typeof(FollowCameraState);

        protected override void WriteStateFields(EHStateWriter Writer)
        {
            base.WriteStateFields(Writer);
            Writer.Write(followCameraState.ZoomValue, "ZoomValue");
            Writer.Write(followCameraState.LocalCameraOffset, "LocalCameraOffset");
            Writer.Write(followCameraState.IsEnabled, "IsEnabled");
        }

        protected override void ReadStateFields(EHStateReader Reader)
        {
            base.ReadStateFields(Reader);
            followCameraState.ZoomValue = Reader.ReadFloat();
            followCameraState.LocalCameraOffset = Reader.ReadVector2();
            followCameraState.IsEnabled = Reader.ReadBool();
        }

        protected override void ApplyLoadedState()
        {
            base.ApplyLoadedState();
            // The base class moves us to z = 0
            transform.position = new Vector3(followCameraState.Position.X, followCameraState.Position.Y, ZOffset);
            r_ZoomValue = followCameraState.ZoomValue;
            cameraContainer.localPosition = followCameraState.LocalCameraOffset;
            r_IsEnabled = followCameraState.IsEnabled;
        }
        #endregion override methods

        public void SetLocalCameraOffset(FVector2 LocalOffset)
        {
            followCameraState.LocalCameraOffset = LocalOffset;
            cameraContainer.localPosition = followCameraState.LocalCameraOffset;
        }

        public void StartCameraShake()
        {
            EHCameraShakeEffect NewDefaultCameraShake = EHGameInstance.Instance.SpawnPoolManager.SpawnEffect(DefaultCameraShakeEffect);
            EffectManagerComponent.ApplyEffect(NewDefaultCameraShake);
        }

        public void StartCameraShake(EHCameraShakeEffect CameraShakePrefab)
        {
            EHCameraShakeEffect NewCameraShake = EHGameInstance.Instance.SpawnPoolManager.SpawnEffect(CameraShakePrefab);
            EffectManagerComponent.ApplyEffect(NewCameraShake);
        }

        public void SetCameraBackgroundColor(Color BackgroundColor)
        {
            CachedMainCamera.backgroundColor = BackgroundColor;
        }
    }
}

