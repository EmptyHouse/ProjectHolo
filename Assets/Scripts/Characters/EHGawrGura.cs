using EmptyHouseGames.ProjectHolo.GameplayEffects;
using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.PlayerState;
using EmptyHouseGames.ProjectHolo.Projectiles;
using UnityEngine;
using EmptyHouseGames.ProjectHolo.Network;
using UnityEngine.Rendering;

namespace EmptyHouseGames.ProjectHolo.Characters
{
    public class EHGawrGura : EHPlayableCharacter
    {
        private class GuraStateHolder : PlayableCharacterStateHolder
        {
            public int TridentChargeFrames;
        }
        public EHGuraTrident GuraTrident { get; set; }
        [SerializeField] private EHTridentHoldEffect GuraTridentHoldEffect;
        [SerializeField] private float MaxDodgeRollSpeed = 10;
        [SerializeField] private EHSuperAttackEffect GreatSakamataStrikeEffect;
        private GuraStateHolder guraStateHolder;

        public int TridentChargeStartFrame
        {
            get => guraStateHolder.TridentChargeFrames;
            private set => guraStateHolder.TridentChargeFrames = value;
        }

        protected override void Awake()
        {
            base.Awake();
            SpriteComponent.shadowCastingMode = ShadowCastingMode.On;
            guraStateHolder = actorStateHolder as GuraStateHolder;
        }

        protected override SceneComponentState InitializeActorStateHolder()
        {
            return new GuraStateHolder();
        }

        public void OnBeginTridentCharge()
        {
            TridentChargeStartFrame = GetGameState<EHGameState>().r_CurrentFrame;
        }

        public void OnTridentAttackStart()
        {
            EffectManagerComponent.RemoveEffectByType(EEffectType.Dash);
            EHTridentHoldEffect TridentHoldEffect = EHGameInstance.Instance.SpawnPoolManager.SpawnEffect(GuraTridentHoldEffect);
            EffectManagerComponent.ApplyEffect(TridentHoldEffect);
        }
    
        public void OnBeginDodgeRoll()
        {
            MovementComponent.SetMaxCustomSpeed(MaxDodgeRollSpeed);
            ActorPhysics.r_Velocity = new FVector2(Mathf.Sign(GetScale().X) * MaxDodgeRollSpeed, ActorPhysics.r_Velocity.Y);
            EffectManagerComponent.RemoveEffectByType(EEffectType.Knockback);
        }

        public void OnBeginDodgeRollEX()
        {
            OnBeginEXMove(1);
            OnBeginDodgeRoll();
        }

        public void OnEndDodgeRoll()
        {
            // EHBaseController OpponentController = CharacterController.GetOpponentController();
            // EHPlayableCharacter OpponentCharacter = OpponentController.PossessedCharacter;
            // if (OpponentCharacter.BoxCollider2D.IsIntersectingCollider(BoxCollider2D))
            // {
            //     EHGameInstance.Instance.PhysicsManager.PushOutHorizontally(OpponentCharacter.BoxCollider2D, BoxCollider2D, true);
            // }

            ActorPhysics.r_Velocity = FVector2.Zero;
        }

        public void OnGreatSakamataStrike()
        {
            EHPlayerState PlayerState = CharacterController.PlayerState;
            if (PlayerState)
            {
                if (!PlayerState.AttemptUseMeter(2))
                {
                    Debug.LogWarning("Not Enough Meter to consume. How did I get here?");
                    return;
                }
            }

            EHSuperAttackEffect AttackEffect = EHGameInstance.Instance.SpawnPoolManager.SpawnEffect(GreatSakamataStrikeEffect);
            EffectManagerComponent.ApplyEffect(AttackEffect);
        }

        protected override System.Type BinaryStateType => typeof(GuraStateHolder);

        protected override void WriteStateFields(EHStateWriter Writer)
        {
            base.WriteStateFields(Writer);
            Writer.Write(guraStateHolder.TridentChargeFrames, "TridentChargeFrames");
        }

        protected override void ReadStateFields(EHStateReader Reader)
        {
            base.ReadStateFields(Reader);
            guraStateHolder.TridentChargeFrames = Reader.ReadInt();
        }

        public override void LoadStateHolder(EHStateHolder ReloadedState)
        {
            base.LoadStateHolder(ReloadedState);
            guraStateHolder = ReloadedState as GuraStateHolder;
        }
    }
}