using EmptyHouseGames.ProjectHolo.Physics;
using UnityEngine;
using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.Animation;
using EmptyHouseGames.ProjectHolo.DataTables;
using EmptyHouseGames.ProjectHolo.GameplayEffects;
using EmptyHouseGames.ProjectHolo.Hitbox;
using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.SpecialFX;

namespace EmptyHouseGames.ProjectHolo.CharacterComponent
{
    public class EHCharacterAttackComponent : EHAttackComponent
    {
        private static readonly int AnimHitConfirm = Animator.StringToHash("HitConfirm");
        private static readonly int Anim_GrabId = Animator.StringToHash("GrabId");
    
        [Header("Grabbing")]
        [Tooltip("The pivot point where we will hold grabbed opponents")]
        [SerializeField] private Transform GrabPivot;
        protected EHPlayableCharacter CachedCharacter;

        protected override void Awake()
        {
            base.Awake();
            CachedCharacter = (EHPlayableCharacter)AssociatedActor;
        }
    
        #region override methods
        protected override bool OnAttack(EHHitbox OurHitbox, EHHitbox OtherHurtbox)
        {
            GetHitDataFromCurrentAnimation(out FHitData CharacterHitData);
            if (VerifyGrab(CharacterHitData, OtherHurtbox, out bool WasGrabbed))
            {
                return WasGrabbed;
            }
            bool WasHit = base.OnAttack(OurHitbox, OtherHurtbox);
            // May want to consider moving this value to be persisted between children so we don't always have to call this function multiple times
            CharacterAnimator.SetDrawOrder(EDrawOrder.TopCharacter);
            return WasHit;
        }
        #endregion override methods

        private bool VerifyGrab(FHitData HitData, EHHitbox OtherHurtbox, out bool WasGrabbed)
        {
            WasGrabbed = false;
            if (HitData.AttackType != EAttackType.Grab) return false;
            if (OtherHurtbox.CachedHitboxComponent.GetAssociatedActor() is EHPlayableCharacter)
            {
                EHPlayableCharacter OpponentCharacter = (EHPlayableCharacter)OtherHurtbox.CachedHitboxComponent
                    .GetAssociatedActor();
                // Can't grab character if they are in hitstun
                if (OpponentCharacter.EffectManagerComponent.ContainsEffectOfType(EEffectType.HitStun))
                {
                    WasGrabbed = false;
                    return true;
                }
            
                if (!OpponentCharacter.MovementComponent.r_IsInAir)
                {
                    int HorizontalInput = CachedCharacter.CharacterController.GetHorizontalAxis();
                    if (HorizontalInput != 0 && CachedCharacter.BoxCollider2D.r_WallCollisionState == EWallCollision.None)
                    {
                        CachedCharacter.MovementComponent.SetIsFacingLeft(HorizontalInput < 0, true);
                        OpponentCharacter.MovementComponent.SetIsFacingLeft(
                            !CachedCharacter.MovementComponent.r_IsFacingLeft, true);
                    }
                    OpponentCharacter.ActorStateMachine.SetInteger(Anim_GrabId, (int)CachedCharacter.GetCharacterType());
                    CachedCharacter.ActorStateMachine.SetTrigger(AnimHitConfirm, 5);
                    CachedCharacter.ActorPhysics.r_Velocity = FVector2.Zero;
                    OpponentCharacter.ActorPhysics.r_Velocity = FVector2.Zero;
                    WasGrabbed = true;
                    OpponentCharacter.SetLocationIgnoreSweep(GrabPivot.position);
                    EHLocalGameMode GameMode = GetGameMode<EHLocalGameMode>();
                    EHHitstunEffect HitstunEffect =
                        EHGameInstance.Instance.SpawnPoolManager.SpawnEffect(GameMode.DefaultHitstunEffect);
                    HitstunEffect.r_HitData = HitData;
                    HitstunEffect.r_WasBlocked = false;
                    HitstunEffect.r_HitStunType = EHCharacterDamageableComponent.EHitStunType.Grab;
                    OpponentCharacter.EffectManagerComponent.RemoveEffectByType(EEffectType.Knockback);
                    CachedCharacter.EffectManagerComponent.RemoveEffectByType(EEffectType.Knockback);
                    OpponentCharacter.EffectManagerComponent.ApplyEffect(HitstunEffect);
                }
            }
            return true;
        }

        [SerializeField] private EHKnockbackEffect PushBlockKnockback;
        public void OnStartPushBlock()
        {
            if (PushBlockKnockback == null)
            {
                Debug.LogWarning("PushBlock has not been setup for our CharacterAttackComponent");
                return;
            }

            float PushBlockDirection = Mathf.Sign(GetActorLocalScale().X);
            EHLocalGameMode GameMode = GetGameMode<EHLocalGameMode>();
            EHKnockbackEffect KnockbackEffect =
                EHGameInstance.Instance.SpawnPoolManager.SpawnEffect(PushBlockKnockback);
            KnockbackEffect.r_KnockbackVelocity =
                new Vector2(KnockbackEffect.r_KnockbackVelocity.X * PushBlockDirection,
                    KnockbackEffect.r_KnockbackVelocity.Y);
            GetOpponentCharacter().EffectManagerComponent.ApplyEffect(KnockbackEffect);
            EHHitFX VisualFX = AssociatedActor.SpawnActor(EHGameInstance.Instance.VisualFX, GetActorPosition());
            VisualFX?.StartHitFX(EHitFXType.PushBlock, PushBlockDirection < 0);
        }

        public override bool ApplyDamageToOpponent(EHDamageableComponent DamageComponent, ref FHitData CharacterHitData,
            out bool WasHitIgnored)
        {
            float ComboDamageDecay = CachedCharacter.CharacterController.PlayerState.GetComboHitScale();
            CharacterHitData.Damage = (int) (ComboDamageDecay * CharacterHitData.Damage);
            bool WasBlocked = base.ApplyDamageToOpponent(DamageComponent, ref CharacterHitData, out WasHitIgnored);
            CharacterAnimator.SetTrigger(AnimHitConfirm, CharacterHitData.HitFreezeFrames + 5);
            return WasBlocked;
        }

        private EHPlayableCharacter GetOpponentCharacter()
        {
            return CachedCharacter.CachedOpponent;
        }
    }    
}