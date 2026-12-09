using EmptyHouseGames.ProjectHolo.Animation;
using EmptyHouseGames.ProjectHolo.Physics;

using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.GameplayEffects
{
    [CreateAssetMenu(fileName = "ParryStartEffect", menuName = "GameplayEffects/ParryStartEffect", order = 1)]
    public class EHParryStartEffect : EHEffect
    {
        private class ParryStartStateHolder : EffectStateHolder
        {
            public EHPhysics2D CachedActorPhysics;
            public EHStateMachine CachedStateMachine;
            public int CachedStateId;
            // The actor's gravity scale before this effect changed it, restored when the effect ends
            public float CachedGravityScale;
        }
        [SerializeField] private float GravityScale;

        private ParryStartStateHolder parryStartStateHolder;
    
        private EHPhysics2D r_CachedActorPhysics
        {
            get => parryStartStateHolder.CachedActorPhysics;
            set => parryStartStateHolder.CachedActorPhysics = value;
        }

        private EHStateMachine r_CachedStateMachine
        {
            get => parryStartStateHolder.CachedStateMachine;
            set => parryStartStateHolder.CachedStateMachine = value;
        }

        private int r_CachedStateId
        {
            get => parryStartStateHolder.CachedStateId;
            set => parryStartStateHolder.CachedStateId = value;
        }

        private float r_CachedGravityScale
        {
            get => parryStartStateHolder.CachedGravityScale;
            set => parryStartStateHolder.CachedGravityScale = value;
        }

        public override void LoadStateHolder(EHStateHolder ReloadState)
        {
            base.LoadStateHolder(ReloadState);
            parryStartStateHolder = ReloadState as ParryStartStateHolder;
        }

        protected override EffectStateHolder CreateNewEffectSaveState()
        {
            return new ParryStartStateHolder();
        }

        protected override void Awake()
        {
            base.Awake();
            parryStartStateHolder = EffectSaveState as ParryStartStateHolder;
        }

        public override void OnBeginEffect()
        {
            base.OnBeginEffect();
            r_EffectManagerComponent.RemoveEffectByType(EEffectType.Dash);
            r_CachedStateMachine = r_EffectManagerComponent.GetAssociatedActor().ActorStateMachine;
            r_CachedStateId = r_CachedStateMachine.GetCurrentAnimationId();
            r_CachedActorPhysics = r_EffectManagerComponent.GetAssociatedActor().ActorPhysics;
            r_CachedStateMachine.OnStateChangedDel += OnStateChangedEvent;
        
            if (r_CachedActorPhysics)
            {
                r_CachedActorPhysics.r_Velocity = FVector2.Zero;
                r_CachedGravityScale = r_CachedActorPhysics.r_GravityScale;
                r_CachedActorPhysics.r_GravityScale = GravityScale * r_CachedActorPhysics.r_GravityScale;
            }
        }
    
        public override void OnEndEffect()
        {
            base.OnEndEffect();
            r_CachedActorPhysics.r_GravityScale = r_CachedGravityScale;
            r_CachedStateMachine.OnStateChangedDel -= OnStateChangedEvent;
        }

        public override void TickEffect()
        {
            base.TickEffect();
            if (r_CachedStateId != r_CachedStateMachine.GetCurrentAnimationId())
            {
                r_ReadyToRemove = true;
            }
        }

        private void OnStateChangedEvent(int StateId)
        {
            r_ReadyToRemove = true;
        }
    }
}