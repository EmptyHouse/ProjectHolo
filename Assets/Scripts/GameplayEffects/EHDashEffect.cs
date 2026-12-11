using EmptyHouseGames.ProjectHolo;
using EmptyHouseGames.ProjectHolo.CharacterComponent;
using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.Physics;
using UnityEngine;
using EmptyHouseGames.ProjectHolo.Network;

namespace EmptyHouseGames.ProjectHolo.GameplayEffects
{
    [CreateAssetMenu(menuName = "GameplayEffects/StandardEffects/DashEffect", fileName = "DashEffect", order = 1)]
    public class EHDashEffect : EHEffect
    {
        protected class DashEffectStateHolder : EffectStateHolder
        {
            public float AdjustedMaxDashSpeed;
            public float AdjustedMinDashSpeed;
            public EHPhysics2D CachedPhysics;
            public EHMovementComponent CachedMovement;
        }
        [SerializeField] private AnimationCurve DashCurve;
        [SerializeField] private float MaxDashSpeed;
        [SerializeField] private float MinDashSpeed;
        [SerializeField] private float LaunchSpeed;

        private DashEffectStateHolder dashEffectStateHolder;
        private float r_AdjustedMaxDashSpeed
        {
            get => dashEffectStateHolder.AdjustedMaxDashSpeed;
            set => dashEffectStateHolder.AdjustedMaxDashSpeed = value;
        }

        private float r_AdjustedMinDashSpeed
        {
            get => dashEffectStateHolder.AdjustedMinDashSpeed;
            set => dashEffectStateHolder.AdjustedMinDashSpeed = value;
        }
        private EHPhysics2D r_CachedPhysics
        {
            get => dashEffectStateHolder.CachedPhysics;
            set => dashEffectStateHolder.CachedPhysics = value;
        }

        private EHMovementComponent r_CachedMovement
        {
            get => dashEffectStateHolder.CachedMovement;
            set => dashEffectStateHolder.CachedMovement = value;
        }
    
        #region override functions

        protected override EffectStateHolder CreateNewEffectSaveState()
        {
            return new DashEffectStateHolder();
        }

        protected override void Awake()
        {
            base.Awake();
            dashEffectStateHolder = EffectSaveState as DashEffectStateHolder;
        }

        public override void InitializeEffect(EHEffectManagerComponent EffectManagerComponent)
        {
            base.InitializeEffect(EffectManagerComponent);
            DurationType = EEffectDuration.Duration;
            EffectType = EEffectType.Dash;
        }

        public override void OnBeginEffect()
        {
            base.OnBeginEffect();
            EHPlayableCharacter Character = (EHPlayableCharacter)r_EffectManagerComponent.GetAssociatedActor();
            r_CachedMovement = Character.MovementComponent;
            r_CachedMovement.SetMaxCustomSpeed(MaxDashSpeed);
            r_CachedPhysics = Character.ActorPhysics;
            r_AdjustedMaxDashSpeed = Mathf.Sign(Character.r_Scale.X) * MaxDashSpeed;
            r_AdjustedMinDashSpeed = Mathf.Sign(Character.r_Scale.X) * MinDashSpeed;
            r_CachedPhysics.r_Velocity = new FVector2(r_AdjustedMaxDashSpeed, LaunchSpeed);
            r_EffectManagerComponent.r_OnEffectAdded += OnEffectAddedEvent;
        }

        public override void TickEffect()
        {
            base.TickEffect();
            if (!r_CachedMovement.r_IsInAir || r_ReadyToRemove)
            {
                r_ReadyToRemove = true;
                return;
            }

            float LerpValue = DashCurve.Evaluate((float) r_FramesPassed / r_DurationFrames);
            float XVel = Mathf.Lerp(r_AdjustedMinDashSpeed, r_AdjustedMaxDashSpeed, LerpValue);
            r_CachedPhysics.r_Velocity = new FVector2(XVel, r_CachedPhysics.r_Velocity.Y);
        }

        public override void OnEndEffect()
        {
            base.OnEndEffect();
            r_EffectManagerComponent.r_OnEffectAdded -= OnEffectAddedEvent;
        }

        private void OnEffectAddedEvent(EEffectType EffectType)
        {
            if (EffectType == EEffectType.HitStun) r_ReadyToRemove = true;
        }

        #region rollback state
        protected override System.Type BinaryStateType => typeof(DashEffectStateHolder);

        protected override void WriteStateFields(EHStateWriter Writer)
        {
            base.WriteStateFields(Writer);
            Writer.Write(dashEffectStateHolder.AdjustedMaxDashSpeed, "AdjustedMaxDashSpeed");
            Writer.Write(dashEffectStateHolder.AdjustedMinDashSpeed, "AdjustedMinDashSpeed");
            Writer.WriteRef(dashEffectStateHolder.CachedPhysics, "CachedPhysics");
            Writer.WriteRef(dashEffectStateHolder.CachedMovement, "CachedMovement");
        }

        protected override void ReadStateFields(EHStateReader Reader)
        {
            base.ReadStateFields(Reader);
            dashEffectStateHolder.AdjustedMaxDashSpeed = Reader.ReadFloat();
            dashEffectStateHolder.AdjustedMinDashSpeed = Reader.ReadFloat();
            dashEffectStateHolder.CachedPhysics = Reader.ReadRef<EHPhysics2D>();
            dashEffectStateHolder.CachedMovement = Reader.ReadRef<EHMovementComponent>();
        }
        #endregion rollback state

        // Legacy holder path. Not used while UsesBinaryState is true; removed when the migration is finished
        public override void LoadStateHolder(EHStateHolder ReloadState)
        {
            base.LoadStateHolder(ReloadState);
            dashEffectStateHolder = ReloadState as DashEffectStateHolder;
        }

        #endregion
    }

}