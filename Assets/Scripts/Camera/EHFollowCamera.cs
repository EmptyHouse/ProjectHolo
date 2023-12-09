using System.Collections.Generic;
using UnityEngine;
using EmptyHouseGames.ProjectHolo;
using UnityEngine.Serialization;

public class EHFollowCamera : EHActor
{
    protected class FollowCameraState : ActorState
    {
        public float ZoomValue;
        public FVector2 LocalCameraOffset;
    }

    private FollowCameraState followCameraState;
    [SerializeField, Range(0.0f, 1.0f)]
    private float CameraFollowSpeed = 1f;
    public FVector2 CameraOffset;
    private List<EHPlayableCharacter> CachedCharacterList = new List<EHPlayableCharacter>();
    [SerializeField]
    private List<Camera> AssociatedCameras;
    private Camera CachedMainCamera;
    [SerializeField]
    private Transform cameraContainer;
    public Transform CameraContainer => cameraContainer;
    private float DefaultOrthographicSize;
    public float r_ZoomValue
    {
        get => followCameraState.ZoomValue;
        set
        {
            followCameraState.ZoomValue = value;
            foreach (Camera Cam in AssociatedCameras) Cam.orthographicSize = DefaultOrthographicSize * value;
        }
    }
    private float ZOffset;

    #region monobehaviour methods
    protected override void Awake()
    {
        base.Awake();
        followCameraState = (FollowCameraState)actorState;
        followCameraState.ZoomValue = transform.position.z;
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
        UpdateZoom();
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
        r_Position = new FVector2(NewPosition.X, NewPosition.Y);
    }

    private void UpdateZoom()
    {
        // EHGameState GameState = EHGameInstance.Instance.GameState;
        // float Player1X = GameState.PlayerControllers[0].PossessedCharacter.GetLocation().X;
        // float Player2X = GameState.PlayerControllers[1].PossessedCharacter.GetLocation().X;
        // float Distance = Mathf.Abs(Player1X - Player2X);
        // float GoalZoom = 1;
        // if (Distance <= BeginZoomDistance)
        // {
        //     GoalZoom = Mathf.Lerp(MinZoom, 1f, Distance / BeginZoomDistance);
        // }
        // if (r_ZoomValue != GoalZoom)
        //     r_ZoomValue = GoalZoom;
    }

    public override EHStateHolder SaveStateHolder()
    {
        return followCameraState;
    }

    public override void LoadStateHolder(EHStateHolder ReloadState)
    {
        base.LoadStateHolder(ReloadState);
        followCameraState = (FollowCameraState)ReloadState;
        Vector3 Position = transform.position;
        Position.z = ZOffset;
        transform.position = Position;
        cameraContainer.localPosition = followCameraState.LocalCameraOffset;
    }

    public FRect2D GetCameraBounds()
    {
        float AspectRatio = CachedMainCamera.aspect;
        float Size = CachedMainCamera.orthographicSize * 2f;
        FVector2 BoundsSize = new FVector2(Size * AspectRatio, Size);
        FRect2D Bounds = new FRect2D();

        Bounds.RectPosition = r_Position - BoundsSize / 2f;
        Bounds.RectSize = BoundsSize;
        
        return Bounds;
    }
    #endregion override methods

    public void SetLocalCameraOffset(FVector2 LocalOffset)
    {
        followCameraState.LocalCameraOffset = LocalOffset;
        cameraContainer.localPosition = followCameraState.LocalCameraOffset;
    }

    public void StartCameraShake()
    {
        EHCameraShakeEffect CameraShakeEffect = ScriptableObject.CreateInstance<EHCameraShakeEffect>();
        CameraShakeEffect.ShakeIntensity = .1f;
        CameraShakeEffect.SetDurationFrames(10);
        EffectManagerComponent.ApplyEffect(CameraShakeEffect);
    }

    public void SetCameraBackgroundColor(Color BackgroundColor)
    {
        CachedMainCamera.backgroundColor = BackgroundColor;
    }
}
