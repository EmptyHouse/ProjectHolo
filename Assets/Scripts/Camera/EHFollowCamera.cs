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

        [SerializeField, Range(0.0f, 1.0f)] private float CameraFollowSpeed = 1f;
        [SerializeField] private FVector2 CameraOffset; private List<EHPlayableCharacter> CachedCharacterList = new List<EHPlayableCharacter>();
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
                foreach (UnityEngine.Camera Cam in AssociatedCameras) Cam.orthographicSize = DefaultOrthographicSize * value;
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
        }

        public void Start()
        {
            foreach (EHBaseController Character in EHGameInstance.Instance.GameState.PlayerControllers)
            {
                CachedCharacterList.Add(Character.PossessedCharacter);
            }
        }
        #endregion monobehaviour methods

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

        private void UpdatePosition()
        {
            Bounds bounds = new Bounds();
            foreach (EHPlayableCharacter Character in CachedCharacterList)
            {
                bounds.Encapsulate(Character.r_Position);
            }
            FVector2 GoalPosition = new FVector2(bounds.center.x, bounds.center.y) + CameraOffset;
            FVector2 NewPosition = FVector2.Lerp(r_Position, GoalPosition, CameraFollowSpeed);
            r_Position = new FVector2(ClampToWorld(NewPosition.X), NewPosition.Y);
        }

        // Aspect used to work out how wide the view is. A fixed value rather than the screen's, because the camera's
        // position is rollback state and has to be the same on both machines
        private const float ReferenceAspect = 16f / 9f;

        /// <summary>
        /// Keeps the view inside the stage bounds when the stage is wider than the view. Characters can stand right at
        /// the stage bound, so without this the camera would show past the end of the world
        /// </summary>
        private float ClampToWorld(float CameraX)
        {
            if (!(EHGameInstance.Instance.GameMode is EHLocalGameMode LocalGameMode) || !LocalGameMode.GameWorldSettings)
            {
                return CameraX;
            }
            float HalfViewWidth = DefaultOrthographicSize * r_ZoomValue * ReferenceAspect;
            float MinX = LocalGameMode.GameWorldSettings.MinBounds + HalfViewWidth;
            float MaxX = LocalGameMode.GameWorldSettings.MaxBounds - HalfViewWidth;
            if (MinX > MaxX)
            {
                return CameraX;
            }
            return Mathf.Clamp(CameraX, MinX, MaxX);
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

