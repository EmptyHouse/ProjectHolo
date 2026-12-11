using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.Managers;
using UnityEngine;
using EmptyHouseGames.ProjectHolo.Network;
using UnityEngine.Serialization;

namespace EmptyHouseGames.ProjectHolo.GameplayEffects
{
    public class EHHitFreezeEffect : EHEffect
    {
        private class HitFreezeStateHolder : EffectStateHolder
        {
            public bool ShakeCharacter;
        }

        private HitFreezeStateHolder hitFreezeStateHolder;

        public bool r_ShakeCharacter
        {
            get => hitFreezeStateHolder.ShakeCharacter;
            set => hitFreezeStateHolder.ShakeCharacter = value;
        }
    
        private const float OffsetCharacterShake = .05f;

        protected override EffectStateHolder CreateNewEffectSaveState()
        {
            return new HitFreezeStateHolder();
        }

        protected override void Awake()
        {
            base.Awake();
            EffectType = EEffectType.HitFreeze;
            DurationType = EEffectDuration.Duration;
            hitFreezeStateHolder = EffectSaveState as HitFreezeStateHolder;
        }

        public override void OnBeginEffect()
        {
            base.OnBeginEffect();
            EHActor AssociatedActor = r_EffectManagerComponent.GetAssociatedActor();
            AssociatedActor.SetActorTimeScale(0);
        }

        public override void TickEffect()
        {
            base.TickEffect();
        
            if (r_ShakeCharacter)
            {
                EHActor AssociatedActor = r_EffectManagerComponent.GetAssociatedActor();
                AssociatedActor.SpriteComponent.transform.localPosition = Vector2.right * (Mathf.Sin(r_FramesPassed * Mathf.PI / 2f + (Mathf.PI / 2f)) * OffsetCharacterShake);
            }
        }

        public override void OnEndEffect()
        {
            base.OnEndEffect();
            r_ShakeCharacter = false;
            EHActor AssociatedActor = r_EffectManagerComponent.GetAssociatedActor();
            if (AssociatedActor is EHPlayableCharacter)
            {
                EHPlayableCharacter Char = (EHPlayableCharacter) AssociatedActor;
                EHPlayableCharacter Opponent = EHGameInstance.Instance.GameState.GetOpponentController(Char.CharacterController).PossessedCharacter;
                if (Opponent.EffectManagerComponent.ContainsEffectOfType(EEffectType.Super))
                {
                    return;
                }
            }
            AssociatedActor?.SetActorTimeScale(1);
            AssociatedActor.SpriteComponent.transform.localPosition = Vector2.zero;
        }

        #region rollback state
        protected override System.Type BinaryStateType => typeof(HitFreezeStateHolder);

        protected override void WriteStateFields(EHStateWriter Writer)
        {
            base.WriteStateFields(Writer);
            Writer.Write(hitFreezeStateHolder.ShakeCharacter, "ShakeCharacter");
        }

        protected override void ReadStateFields(EHStateReader Reader)
        {
            base.ReadStateFields(Reader);
            hitFreezeStateHolder.ShakeCharacter = Reader.ReadBool();
        }
        #endregion rollback state

        // Legacy holder path. Not used while UsesBinaryState is true; removed when the migration is finished
        public override void LoadStateHolder(EHStateHolder ReloadState)
        {
            base.LoadStateHolder(ReloadState);
            hitFreezeStateHolder = ReloadState as HitFreezeStateHolder;
        }
    }
}