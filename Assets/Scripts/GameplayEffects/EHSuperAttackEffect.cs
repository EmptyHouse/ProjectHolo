using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo.Camera;
using EmptyHouseGames.ProjectHolo.CharacterComponent;
using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.Projectiles;
using EmptyHouseGames.ProjectHolo.SpecialFX;
using EmptyHouseGames.ProjectHolo.UI;
using EmptyHouseGames.ProjectHolo.UI.HUD;
using UnityEngine;
using EmptyHouseGames.ProjectHolo.Network;

namespace EmptyHouseGames.ProjectHolo.GameplayEffects
{
    [CreateAssetMenu(menuName = "GameplayEffects/SuperAttack", fileName = "SuperAttack", order = 1)]
    public class EHSuperAttackEffect : EHEffect
    {
        private class SuperAttackStateHolder : EffectStateHolder
        {
            public float CachedZoomSize;
            public FVector2 CachedCameraPosition;
            public ESuperAttackStates CurrentState;
            public int TimeThatPassed;
            public List<EHActor> ActorsToFreeze;
            public EHPlayableCharacter CachedActorTarget;
            public EHFollowCamera CachedCamera;
        }
        private enum ESuperAttackStates
        {
            Intro,
            EndIntro,
            Complete,
        }
    
        [SerializeField] private int FramesForIntro;
        [SerializeField] private int FramesForEndIntro;
        [SerializeField] private EHHitFX SuperFX;
        [SerializeField] private FVector2 FXSpawnPoint;
        [SerializeField] private float MaxZoomSize = .6f;
        [SerializeField] private FVector2 CameraOffset;
        [SerializeField] private AnimationCurve ZoomInCurve;
        [SerializeField] private AnimationCurve ZoomOutCurve;
        [SerializeField] private EHBaseProjectile ProjectileToLaunch;
        private EHCinematicUI CinematicUI;// doesn't need to be replicated since it will be the same object at any point

        private SuperAttackStateHolder superAttackStateHolder;

        private float r_CachedZoomSize
        {
            get => superAttackStateHolder.CachedZoomSize;
            set => superAttackStateHolder.CachedZoomSize = value;
        }

        private FVector2 r_CachedCameraPosition
        {
            get => superAttackStateHolder.CachedCameraPosition;
            set => superAttackStateHolder.CachedCameraPosition = value;
        }

        private ESuperAttackStates r_CurrentState
        {
            get => superAttackStateHolder.CurrentState;
            set => superAttackStateHolder.CurrentState = value;
        }

        private int r_TimeThatHasPassed
        {
            get => superAttackStateHolder.TimeThatPassed;
            set => superAttackStateHolder.TimeThatPassed = value;
        }

        private List<EHActor> r_ActorsToFreeze;


        private EHFollowCamera r_CachedCamera
        {
            get => superAttackStateHolder.CachedCamera;
            set => superAttackStateHolder.CachedCamera = value;
        }

        private EHPlayableCharacter r_CachedActorTarget
        {
            get => superAttackStateHolder.CachedActorTarget;
            set => superAttackStateHolder.CachedActorTarget = value;
        }


        #region override methods

        protected override void Awake()
        {
            base.Awake();
            EffectType = EEffectType.Super;
            superAttackStateHolder = EffectSaveState as SuperAttackStateHolder;
        }

        public override void InitializeEffect(EHEffectManagerComponent EffectManagerComponent)
        {
            base.InitializeEffect(EffectManagerComponent);
            EHLocalGameMode GameMode = GetLocalGameMode();
            r_CachedCamera = GameMode.MainGameCamera;
            CinematicUI = ((EHGameHUD) EHGameInstance.Instance.GameHUD).GetCinematicUI();
        }

        public override void OnBeginEffect()
        {
            base.OnBeginEffect();
            r_TimeThatHasPassed = 0;
            EHLocalGameMode GameMode = (EHLocalGameMode)EHGameInstance.Instance.GameMode;
            r_CurrentState = ESuperAttackStates.Intro;
            r_CachedCamera.enabled = false;
            r_CachedCameraPosition = r_CachedCamera.r_Position;
            r_CachedZoomSize = r_CachedCamera.r_ZoomValue;
            r_CachedActorTarget = (EHPlayableCharacter)r_EffectManagerComponent.GetAssociatedActor();
            r_ActorsToFreeze = GameMode.GetAllSpawnedActors();
            CinematicUI.SetState(EHCinematicUI.ECinematicState.Intro);
            foreach (EHActor Actor in r_ActorsToFreeze)
            {
                if(Actor != r_CachedActorTarget) Actor.SetActorTimeScale(0);
            }
        }

        public override void OnEndEffect()
        {
            base.OnEndEffect();
            r_CachedCamera.enabled = true;
            r_CachedCamera.r_ZoomValue = r_CachedZoomSize;
            foreach (EHActor Actor in r_ActorsToFreeze)
            {
                if (Actor)
                {
                    if (Actor.EffectManagerComponent)
                    {
                        if (Actor.EffectManagerComponent.GetFirstEffectOfType(EEffectType.HitFreeze))
                        {
                            continue;
                        }
                    }
                }

                Actor.SetActorTimeScale(1);
            }
        }

        public override void TickEffect()
        {
            base.TickEffect();
            AnimationCurve ZoomCurve = null;
            FVector2 StartPoint = FVector2.Zero;
            FVector2 EndPoint = FVector2.Zero;
            float StartZoom = 0;
            float EndZoom = 0;
            int MaxFrames = 0;
            switch (r_CurrentState)
            {
                case ESuperAttackStates.Intro:
                    ZoomCurve = ZoomInCurve;
                    StartPoint = r_CachedCameraPosition;
                    EndPoint = r_CachedActorTarget.r_Position + CameraOffset;
                    StartZoom = r_CachedZoomSize;
                    EndZoom = MaxZoomSize;
                    MaxFrames = FramesForIntro;
                    if (r_TimeThatHasPassed >= FramesForIntro)
                    {
                        r_CurrentState = ESuperAttackStates.EndIntro;
                        CinematicUI.SetState(EHCinematicUI.ECinematicState.Outro);
                        FVector2 NewFXSpawn = r_CachedActorTarget.r_Position +
                                              new FVector2(Mathf.Sign(r_CachedActorTarget.r_Scale.X) * this.FXSpawnPoint.X, this.FXSpawnPoint.Y);
                        EHHitFX SpawnedFX = r_CachedActorTarget.SpawnActor(SuperFX, NewFXSpawn);
                        SpawnedFX.StartHitFX(EHitFXType.SuperEffect);
                        if (ProjectileToLaunch)
                        {
                            EHBaseProjectile Projectile = r_CachedActorTarget.SpawnActor(ProjectileToLaunch, r_CachedActorTarget.r_Position);
                            Projectile.SetOwner(r_CachedActorTarget);
                            Projectile.OnLaunchProjectile(FVector2.Zero);
                        }
                    }
                    break;
                case ESuperAttackStates.EndIntro:
                    ZoomCurve = ZoomOutCurve;
                    StartPoint = r_CachedActorTarget.r_Position + CameraOffset;
                    EndPoint = r_CachedCameraPosition;
                    StartZoom = MaxZoomSize;
                    EndZoom = r_CachedZoomSize;
                    MaxFrames = FramesForEndIntro;
                    if (r_TimeThatHasPassed >= FramesForEndIntro)
                    {
                        r_CurrentState = ESuperAttackStates.Complete;
                    }
                    break;
                case ESuperAttackStates.Complete:
                    r_ReadyToRemove = true;
                    return;
            }
            float Evaluate = ZoomCurve.Evaluate((float)r_TimeThatHasPassed/FramesForIntro);
            FVector2 CameraPosition = Vector2.Lerp(StartPoint, EndPoint, Evaluate);
            float ZoomValue = Mathf.Lerp(StartZoom, EndZoom, Evaluate);
            r_CachedCamera.r_Position = CameraPosition;
            r_CachedCamera.r_ZoomValue = ZoomValue;
            if (r_TimeThatHasPassed >= MaxFrames)
            {
                r_TimeThatHasPassed = 0;
            }
            else
            {
                r_TimeThatHasPassed++;
            }
            CinematicUI.UpdateCinematic();
        }
        #endregion

        protected override EffectStateHolder CreateNewEffectSaveState()
        {
            return new SuperAttackStateHolder();
        }

        #region rollback state
        protected override System.Type BinaryStateType => typeof(SuperAttackStateHolder);

        protected override void WriteStateFields(EHStateWriter Writer)
        {
            base.WriteStateFields(Writer);
            Writer.Write(superAttackStateHolder.CachedZoomSize, "CachedZoomSize");
            Writer.Write(superAttackStateHolder.CachedCameraPosition, "CachedCameraPosition");
            Writer.Write((int)superAttackStateHolder.CurrentState, "CurrentState");
            Writer.Write(superAttackStateHolder.TimeThatPassed, "TimeThatPassed");
            Writer.WriteRefList(r_ActorsToFreeze, "ActorsToFreeze");
            Writer.WriteRef(superAttackStateHolder.CachedActorTarget, "CachedActorTarget");
            Writer.WriteRef(superAttackStateHolder.CachedCamera, "CachedCamera");
        }

        protected override void ReadStateFields(EHStateReader Reader)
        {
            base.ReadStateFields(Reader);
            superAttackStateHolder.CachedZoomSize = Reader.ReadFloat();
            superAttackStateHolder.CachedCameraPosition = Reader.ReadVector2();
            superAttackStateHolder.CurrentState = (ESuperAttackStates)Reader.ReadInt();
            superAttackStateHolder.TimeThatPassed = Reader.ReadInt();
            // The list belongs to this effect (OnBeginEffect gets a new one from the game mode), so it is refilled in place
            if (r_ActorsToFreeze == null) r_ActorsToFreeze = new List<EHActor>();
            Reader.ReadRefListInto(r_ActorsToFreeze);
            superAttackStateHolder.CachedActorTarget = Reader.ReadRef<EHPlayableCharacter>();
            superAttackStateHolder.CachedCamera = Reader.ReadRef<EHFollowCamera>();
        }
        #endregion rollback state

        // Legacy holder path. Not used while UsesBinaryState is true; removed when the migration is finished
public override EHStateHolder SaveStateHolder()
        {
            // r_ActorsToFreeze is null until the effect has been started once (e.g. while it sits in the spawn pool)
            superAttackStateHolder.ActorsToFreeze = r_ActorsToFreeze != null ? new List<EHActor>(r_ActorsToFreeze) : null;
            return base.SaveStateHolder();
        }

        public override void LoadStateHolder(EHStateHolder ReloadState)
        {
            base.LoadStateHolder(ReloadState);
            superAttackStateHolder = ReloadState as SuperAttackStateHolder;
            // Copy so the live game never changes the saved state we loaded from
            r_ActorsToFreeze = superAttackStateHolder.ActorsToFreeze != null ? new List<EHActor>(superAttackStateHolder.ActorsToFreeze) : null;
        }
    }
}