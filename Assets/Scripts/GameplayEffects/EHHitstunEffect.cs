using System;
using UnityEngine;
using EmptyHouseGames.ProjectHolo.Network;

using EmptyHouseGames.ProjectHolo.CharacterComponent;
using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.Controllers;
using EmptyHouseGames.ProjectHolo.DataTables;
using EmptyHouseGames.ProjectHolo.Managers;

namespace EmptyHouseGames.ProjectHolo.GameplayEffects
{
    [Serializable]
    public class EHHitstunEffect : EHEffect
    {
        private static readonly int Anim_Hitstun = Animator.StringToHash("HitStun");
        private static readonly int Anim_VerticalVelocity = Animator.StringToHash("VVelocity");
        private static readonly int Anim_WasHit = Animator.StringToHash("WasHit");
        private static readonly int Anim_HitStunType = Animator.StringToHash("HitType");

        private class HitStunStateHolder : EffectStateHolder
        {
            public EHCharacterDamageableComponent.EHitStunType HitStunType;
            public EHActor Instigator;
            public EHActor AssociatedActor;
            public FHitData HitData;
            public bool WasBlocked;
        }
    
        // Serialize
        private HitStunStateHolder hitStunStateHolder;
        public EHCharacterDamageableComponent.EHitStunType r_HitStunType
        {
            get => hitStunStateHolder.HitStunType;
            set => hitStunStateHolder.HitStunType = value;
        }

        public EHActor r_Instigator
        {
            get => hitStunStateHolder.Instigator;
            set => hitStunStateHolder.Instigator = value;
        }

        public FHitData r_HitData
        {
            get => hitStunStateHolder.HitData;
            set => hitStunStateHolder.HitData = value;
        }

        public bool r_WasBlocked
        {
            get => hitStunStateHolder.WasBlocked;
            set => hitStunStateHolder.WasBlocked = value;
        }

        private EHActor r_AssociatedActor
        {
            get => hitStunStateHolder.AssociatedActor;
            set => hitStunStateHolder.AssociatedActor = value;
        }

        protected override void Awake()
        {
            base.Awake();
            EffectType = EEffectType.HitStun;
            DurationType = EEffectDuration.Duration;
            hitStunStateHolder = EffectSaveState as HitStunStateHolder;
        }

        protected override EffectStateHolder CreateNewEffectSaveState()
        {
            return new HitStunStateHolder();
        }

        public override void OnBeginEffect()
        {
            base.OnBeginEffect();
            r_AssociatedActor = r_EffectManagerComponent.GetAssociatedActor();
            if (!r_AssociatedActor) return;

            if (r_AssociatedActor.ActorStateMachine)
            {
                r_AssociatedActor.ActorStateMachine.SetInteger(Anim_HitStunType, (int) r_HitStunType);
                r_AssociatedActor.ActorStateMachine.SetTrigger(Anim_WasHit);
                r_AssociatedActor.ActorStateMachine.SetBool(Anim_Hitstun, true);
                if (r_AssociatedActor.ActorPhysics != null)
                {
                    r_AssociatedActor?.ActorStateMachine.SetFloat(Anim_VerticalVelocity, r_AssociatedActor.ActorPhysics.r_Velocity.Y);
                }
                r_AssociatedActor.ActorStateMachine.UpdateAnimationFrame();
            }
        
            // NOTE: revisit this in case we need to manually update the animator after being hit
            //AssociatedActor?.CharacterAnimator.UpdateAnimatorZeroTime();
            r_ReadyToRemove = false;
            EHPlayableCharacter AssociatedCharacter = (EHPlayableCharacter) r_AssociatedActor;
            if (!r_WasBlocked)
            {
                EHBaseController OpponentController =
                    EHGameInstance.Instance.GameState.GetOpponentController(AssociatedCharacter.CharacterController);
                if (OpponentController != null)
                {
                    OpponentController.PlayerState.IncrementComboCount(r_HitData.Damage, r_Instigator);
                }
            }
        }

        public override void TickEffect()
        {
            if (r_AssociatedActor.r_ActorTimeScale <= 0) return;
            base.TickEffect();
        }

        public override void OnEndEffect()
        {
            base.OnEndEffect();
            EHActor AssociatedActor = r_EffectManagerComponent.GetAssociatedActor();
            AssociatedActor?.ActorStateMachine?.SetBool(Anim_Hitstun, false);
        }

        public int GetHitstunFramesRemaining() => r_DurationFrames - r_FramesPassed;

        #region rollback state
        protected override System.Type BinaryStateType => typeof(HitStunStateHolder);

        protected override void WriteStateFields(EHStateWriter Writer)
        {
            base.WriteStateFields(Writer);
            Writer.Write((int)hitStunStateHolder.HitStunType, "HitStunType");
            Writer.WriteRef(hitStunStateHolder.Instigator, "Instigator");
            Writer.WriteRef(hitStunStateHolder.AssociatedActor, "AssociatedActor");
            hitStunStateHolder.HitData.WriteState(Writer);
            Writer.Write(hitStunStateHolder.WasBlocked, "WasBlocked");
        }

        protected override void ReadStateFields(EHStateReader Reader)
        {
            base.ReadStateFields(Reader);
            hitStunStateHolder.HitStunType = (EHCharacterDamageableComponent.EHitStunType)Reader.ReadInt();
            hitStunStateHolder.Instigator = Reader.ReadRef<EHActor>();
            hitStunStateHolder.AssociatedActor = Reader.ReadRef<EHActor>();
            hitStunStateHolder.HitData.ReadState(Reader);
            hitStunStateHolder.WasBlocked = Reader.ReadBool();
        }
        #endregion rollback state

        // Legacy holder path. Not used while UsesBinaryState is true; removed when the migration is finished
        public override void LoadStateHolder(EHStateHolder ReloadState)
        {
            base.LoadStateHolder(ReloadState);
            hitStunStateHolder = ReloadState as HitStunStateHolder;
        }
    }
}