using EmptyHouseGames.ProjectHolo.CharacterComponent;
using EmptyHouseGames.ProjectHolo.Physics;

using UnityEngine;
using EmptyHouseGames.ProjectHolo.Network;
using UnityEngine.Serialization;

namespace EmptyHouseGames.ProjectHolo.GameplayEffects
{
    [CreateAssetMenu(fileName = "GuraTridentEffect", menuName = "GameplayEffects/Gura/GuraTridentEffect", order = 1)]
    public class EHTridentHoldEffect : EHEffect
    {
        [FormerlySerializedAs("GravityScale")] [SerializeField] private float AdjustedGravityScale = 0.5f;

        private class TridentEffectStateHolder : EffectStateHolder
        {
            public float OriginalGravityValue;
        }

        private TridentEffectStateHolder tridentEffectStateHolder;

        private float r_OriginalGravityValue
        {
            get => tridentEffectStateHolder.OriginalGravityValue;
            set => tridentEffectStateHolder.OriginalGravityValue = value;
        }

        protected override EffectStateHolder CreateNewEffectSaveState()
        {
            return new TridentEffectStateHolder();
        }

        protected override void Awake()
        {
            base.Awake();
            tridentEffectStateHolder = EffectSaveState as TridentEffectStateHolder;
        }

        public override void InitializeEffect(EHEffectManagerComponent EffectManagerComponent)
        {
            base.InitializeEffect(EffectManagerComponent);
            EffectType = EEffectType.GuraTridentHold;
            DurationType = EEffectDuration.Duration;
        }

        public override void OnBeginEffect()
        {
            base.OnBeginEffect();
            EHPhysics2D Physics = r_EffectManagerComponent.GetAssociatedActor().ActorPhysics;
            if (Physics != null)
            {
                Physics.r_Velocity = new FVector2(0, 0);
                r_OriginalGravityValue = Physics.r_GravityScale;
                Physics.r_GravityScale = r_OriginalGravityValue * AdjustedGravityScale;
            }
        }

        public override void OnEndEffect()
        {
            EHPhysics2D Physics = r_EffectManagerComponent.GetAssociatedActor().ActorPhysics;
            if (Physics != null)
            {
                Physics.r_GravityScale = r_OriginalGravityValue;
            }
        }

        #region rollback state
        protected override System.Type BinaryStateType => typeof(TridentEffectStateHolder);

        protected override void WriteStateFields(EHStateWriter Writer)
        {
            base.WriteStateFields(Writer);
            Writer.Write(tridentEffectStateHolder.OriginalGravityValue, "OriginalGravityValue");
        }

        protected override void ReadStateFields(EHStateReader Reader)
        {
            base.ReadStateFields(Reader);
            tridentEffectStateHolder.OriginalGravityValue = Reader.ReadFloat();
        }
        #endregion rollback state

        // Legacy holder path. Not used while UsesBinaryState is true; removed when the migration is finished
public override void LoadStateHolder(EHStateHolder ReloadState)
        {
            base.LoadStateHolder(ReloadState);
            tridentEffectStateHolder = ReloadState as TridentEffectStateHolder;
        }
    }
}