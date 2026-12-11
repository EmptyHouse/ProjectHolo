using EmptyHouseGames.ProjectHolo.CharacterComponent;
using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.Controllers;
using EmptyHouseGames.ProjectHolo.Managers;
using UnityEngine;
using EmptyHouseGames.ProjectHolo.Network;

namespace EmptyHouseGames.ProjectHolo.GameplayEffects
{
    [CreateAssetMenu(fileName = "KnockbackEffect", menuName = "GameplayEffects/StandardEffects/Knockback", order = 1)]
    public class EHKnockbackEffect : EHEffect
    {
        private class KnockbackEffectStateHolder : EffectStateHolder
        {
            public EHActor KnockbackInstigator;
            public FVector2 KnockbackVelocity;
            public EHPlayableCharacter TargetCharacter;
        }

        [SerializeField] private FVector2 KnockbackVelocity;
        private KnockbackEffectStateHolder knockbackStateHolder;


        public EHActor KnockbackInstigator
        {
            get => knockbackStateHolder.KnockbackInstigator;
            set => knockbackStateHolder.KnockbackInstigator = value;
        }

        public FVector2 r_KnockbackVelocity
        {
            get => knockbackStateHolder.KnockbackVelocity;
            set => knockbackStateHolder.KnockbackVelocity = value;
        }

        private EHPlayableCharacter TargetCharacterForKnockback
        {
            get => knockbackStateHolder.TargetCharacter;
            set => knockbackStateHolder.TargetCharacter = value;
        }

        protected override EffectStateHolder CreateNewEffectSaveState()
        {
            return new KnockbackEffectStateHolder();
        }

        protected override void Awake()
        {
            base.Awake();
            knockbackStateHolder = EffectSaveState as KnockbackEffectStateHolder;
            r_KnockbackVelocity = KnockbackVelocity;
        }

        public override void InitializeEffect(EHEffectManagerComponent EffectManagerComponent)
        {
            base.InitializeEffect(EffectManagerComponent);
            EffectType = EEffectType.Knockback;
            DurationType = EEffectDuration.Duration;
        }

        public override void OnBeginEffect()
        {
            base.OnBeginEffect();
            EHPlayableCharacter Actor = (EHPlayableCharacter)r_EffectManagerComponent.GetAssociatedActor();
            TargetCharacterForKnockback = Actor;
            EHBaseController OpponentController = Actor.CharacterController.GetOpponentController();
            EHPlayableCharacter OpponentCharacter = OpponentController.PossessedCharacter;
            float XKnockbackCheck = r_KnockbackVelocity.X * (int)(Actor.BoxCollider2D.r_WallCollisionState);
            if (XKnockbackCheck > 0.001f)
            {
            
            
                if (KnockbackInstigator == OpponentCharacter &&
                    !OpponentCharacter.MovementComponent.r_IsInAir
                    && OpponentCharacter.ActorPhysics.r_Velocity.Y < .001f)
                {
                    // The only time we won't give knockback to an opponent is if its a grab state
                    int AttackId = OpponentCharacter.ActorStateMachine.GetCurrentAnimationId();
                    if (!OpponentCharacter.ActorStateMachine.GetStateById(AttackId).IsGrabState)
                    {
                        ApplyKnockbackEffectToOpponent(OpponentCharacter.EffectManagerComponent);
                    }
                }
            
            }
            TargetCharacterForKnockback.ActorPhysics.r_Velocity = r_KnockbackVelocity;
            TargetCharacterForKnockback.MovementComponent.AnimIgnoreMovementUpdate = true;
        }

        public override void OnEndEffect()
        {
            base.OnEndEffect();
            TargetCharacterForKnockback.MovementComponent.AnimIgnoreMovementUpdate = false;
            r_KnockbackVelocity = KnockbackVelocity;// doing this here to reassign the default velocity value
        }
    
        public override void TickEffect()
        {
            base.TickEffect();
            if (TargetCharacterForKnockback.MovementComponent.r_IsInAir || 
                TargetCharacterForKnockback.ActorPhysics.r_Velocity.Y > 0f)
            {
                r_ReadyToRemove = true;
                return;
            }
            FVector2 UpdatedVelocity = TargetCharacterForKnockback.ActorPhysics.r_Velocity;
            UpdatedVelocity.X = r_KnockbackVelocity.X;
            TargetCharacterForKnockback.ActorPhysics.r_Velocity = UpdatedVelocity;
        }

        private void ApplyKnockbackEffectToOpponent(EHEffectManagerComponent OpponentEffectManager)
        {
            EHLocalGameMode GameMode = GetLocalGameMode();
            EHKnockbackEffect OpponentKnockbackEffect =
                EHGameInstance.Instance.SpawnPoolManager.SpawnEffect(GameMode.DefaultKnockbackEffect);
            OpponentKnockbackEffect.KnockbackInstigator = KnockbackInstigator;
            float XVelocity = -r_KnockbackVelocity.X;
            OpponentKnockbackEffect.r_KnockbackVelocity = new FVector2(XVelocity, 0);
            OpponentKnockbackEffect.SetDurationFrames(r_DurationFrames);
            OpponentEffectManager.ApplyEffect(OpponentKnockbackEffect);
            r_ReadyToRemove = true;
        }

        #region rollback state
        protected override System.Type BinaryStateType => typeof(KnockbackEffectStateHolder);

        protected override void WriteStateFields(EHStateWriter Writer)
        {
            base.WriteStateFields(Writer);
            Writer.WriteRef(knockbackStateHolder.KnockbackInstigator, "KnockbackInstigator");
            Writer.Write(knockbackStateHolder.KnockbackVelocity, "KnockbackVelocity");
            Writer.WriteRef(knockbackStateHolder.TargetCharacter, "TargetCharacter");
        }

        protected override void ReadStateFields(EHStateReader Reader)
        {
            base.ReadStateFields(Reader);
            knockbackStateHolder.KnockbackInstigator = Reader.ReadRef<EHActor>();
            knockbackStateHolder.KnockbackVelocity = Reader.ReadVector2();
            knockbackStateHolder.TargetCharacter = Reader.ReadRef<EHPlayableCharacter>();
        }
        #endregion rollback state

        // Legacy holder path. Not used while UsesBinaryState is true; removed when the migration is finished
        public override void LoadStateHolder(EHStateHolder ReloadState)
        {
            base.LoadStateHolder(ReloadState);
            knockbackStateHolder = ReloadState as KnockbackEffectStateHolder;
        }
    }
}