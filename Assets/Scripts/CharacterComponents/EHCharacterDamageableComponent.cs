using EmptyHouseGames.ProjectHolo.Animation;
using EmptyHouseGames.ProjectHolo.Audio;

using UnityEngine;
using EmptyHouseGames.ProjectHolo.Network;
using UnityEngine.Events;
using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.DataTables;
using EmptyHouseGames.ProjectHolo.GameplayEffects;
using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.PlayerState;

namespace EmptyHouseGames.ProjectHolo.CharacterComponent
{
    public class EHCharacterDamageableComponent : EHDamageableComponent
    {
        protected class CharacterDamageableStateHolder : DamageableStateHolder
        {
            public UnityAction<FHitData> OnCharacterWasHit;
        }
    
        public UnityAction<FHitData> OnCharacterHitEarly; // Should be used primarily for AI controllers. Don't worry about serializing this value
        public UnityAction<FHitData> r_OnCharacterWasHit;
        public UnityAction OnTrainingHealthReset;
        public enum EHitStunType
        {
            None,
            HitStun,
            ShieldStun,
            Grab,
            Knockdown,
        }

        // Mark this value true if we can block
        [HideInInspector] public bool AnimCanBlock = false;
        [HideInInspector] public bool AnimOverheadInvulnerable = false;
    
        protected EHPlayableCharacter CachedCharacter;
        private EHCharacterInputComponent InputComponent;
        protected CharacterDamageableStateHolder characterDamageStateHolder;

        protected override void Awake()
        {
            base.Awake();
            InputComponent = GetComponent<EHCharacterInputComponent>();
            CachedCharacter = (EHPlayableCharacter) AssociatedActor;
            if (CachedCharacter != null)
            {
                EHCharacterStats Stats =
                    EHGameInstance.Instance.DataTableManager.GetCharacterDataById(CachedCharacter.GetCharacterId()).CharacterStats;
                MaxHealth = Stats.MaxHealth;
                r_Health = MaxHealth;
            }

            characterDamageStateHolder = damageStateHolder as CharacterDamageableStateHolder;
        }

        public MonoBehaviour BaseBehaviour => this;

        #region override functions
        public override bool TakeDamage(EHAttackComponent AttackSource,  ref FHitData HitData, out bool WasHitIgnored)
        {
            if (AnimOverheadInvulnerable && HitData.AttackHeight == EAttackHeight.Overhead)
            {
                WasHitIgnored = true;
                return false;
            }

            WasHitIgnored = false;
            // AssociatedActor.ApplyHitFreeze(HitData.HitFreezeFrames);
            OnCharacterHitEarly?.Invoke(HitData);// Primarily used for AI to determine if they should block or not
            EHActor SourceOwner = AttackSource.GetActorOwner();
        
            // Apply hitstun
            bool HitFromLeft = SourceOwner.r_Position.X - GetActorPosition().X < 0;
            bool WasBlocking = false;
            if (AnimCanBlock)
            {
                // Need the old hitstun to know if we should for the player to continue blocking
                EHHitstunEffect CurrentHitstunEffect = null;
                if (CachedCharacter.EffectManagerComponent.ContainsEffectOfType(EEffectType.HitStun))
                {
                    CurrentHitstunEffect = (EHHitstunEffect)CachedCharacter.EffectManagerComponent.GetFirstEffectOfType(EEffectType.HitStun);
                }
            
                FVector2Int InputDirection = InputComponent.GetInputDirection();
                WasBlocking =  (CurrentHitstunEffect && CurrentHitstunEffect.r_WasBlocked) || (HitFromLeft ? -1 : 1) * InputDirection.X < 0;
                if (WasBlocking)
                {
                    if (!CachedCharacter.MovementComponent.r_IsInAir)
                    {
                        if (HitData.AttackHeight == EAttackHeight.Low)
                        {
                            WasBlocking = InputDirection.Y < 0;
                        }
                        else if (HitData.AttackHeight == EAttackHeight.Overhead)
                        {
                            WasBlocking = InputDirection.Y >= 0;
                        }
                    }
                }
            }
            EHLocalGameMode GameMode = (EHLocalGameMode)EHGameInstance.Instance.GameMode;
        
            // Check for was counter hit
            FGlobalGameData GameData = EHGameInstance.Instance.GlobalGameData;
            bool WasCharacterCountered = false;
            if (CachedCharacter.IsAttacking)
            {
                HitData.Damage = (int)(HitData.Damage * GameData.CounterHitDamageScale);
                HitData.HitStunFrames += GameData.CounterHitFrameAdd;
                HitData.HitFreezeFrames += GameData.CounterFreezeFrames;
                WasCharacterCountered = true;
            }

            EHHitFreezeEffect HitFreeze =
                EHGameInstance.Instance.SpawnPoolManager.SpawnEffect(GameMode.DefaultHitFreezEffect);
            HitFreeze.SetDurationFrames(HitData.HitFreezeFrames);
            HitFreeze.r_ShakeCharacter = !WasBlocking;

            if (!WasBlocking)
            {
                base.TakeDamage(AttackSource, ref HitData, out WasHitIgnored);
            }
            else
            {
                // Apply chip damage
                if (r_Health < MaxHealth)
                {
                    int NewDamage = (int)(HitData.Damage * 0.05f);
                    if (r_Health - NewDamage <= 0)
                    {
                        NewDamage = r_Health - 1;
                    }

                    HitData.Damage = NewDamage;
                    base.TakeDamage(AttackSource, ref HitData, out WasHitIgnored);
                }
            }
        
        
            // Incrementing Both Player's meters
            EHPlayerState ThisCharacterPlayerState = CachedCharacter.CharacterController.PlayerState;
            ThisCharacterPlayerState.IncrementMeter(HitData.Damage, WasBlocking ? EMeterType.BlockedHit : EMeterType.WasHit);
        
            if (SourceOwner != null && SourceOwner is EHPlayableCharacter Character)
            {
                Character.CharacterController.PlayerState.IncrementMeter(HitData.Damage, WasBlocking ? EMeterType.HitBlocked : EMeterType.HitConfirm);
                if (WasCharacterCountered)
                {
                    Character.CharacterController.PlayerState.OnEventNotice?.Invoke(EEventNoticeType.Counter);
                }

                HitData.HitStunFrames -= Character.CharacterController.PlayerState.GetComboBreakPenalty();
                CachedCharacter.MovementComponent.SetIsFacingLeft(!Character.MovementComponent.r_IsFacingLeft, true);
            }
        
        
        
            // Play Audio On Hit ///////////////////////////////////////////////////////////////////////////////////////////
            if (WasBlocking)
            {
                AssociatedActor.OnPlayAudioById(EHAudioActorComponent.HitBlockSoundFX);
            }
            else
            {
                if (HitData.HitAudioOverride != null)
                {
                    AssociatedActor.OnPlayAudio(HitData.HitAudioOverride);

                }
                else
                {
                    AssociatedActor.OnPlayAudioById(EHAudioActorComponent.HitConfirmSoundFX);
                }
            }
            ////////////////////////////////////////////////////////////////////////////////////////////////////////////////
            // NOTE: We may want draw order to be in the PlayableCharacter instead
            CharacterAnimator.SetDrawOrder(EDrawOrder.BottomCharacter);
            int HitStunFrames = WasBlocking ? HitData.ShieldStunFrames : HitData.HitStunFrames;
        
            // Add Burst Meter On Hit
            ThisCharacterPlayerState.IncrementBurst(HitData.Damage * (WasBlocking ? GameData.BurstDamageScaleBlock : GameData.BurstDamageScaleHit));
        
            // Apply the appropriate animation events
            float KnockbackSign = Mathf.Sign(AttackSource.GetAssociatedActor().GetActorAttackDirection());
            EHHitstunEffect HitstunEffect = null;
            if (HitData.AttackType != EAttackType.NoHitstun)
            {
                HitstunEffect = EHGameInstance.Instance.SpawnPoolManager.SpawnEffect(GameMode.DefaultHitstunEffect);
                HitstunEffect.SetDurationFrames(HitStunFrames);
                HitstunEffect.r_HitData = HitData;
                HitstunEffect.r_HitStunType = WasBlocking ? EHitStunType.ShieldStun : EHitStunType.HitStun;
                HitstunEffect.r_WasBlocked = WasBlocking;
                HitstunEffect.r_Instigator = AttackSource.GetAssociatedActor();
            }
            EHKnockbackEffect KnockbackEffect = EHGameInstance.Instance.SpawnPoolManager.SpawnEffect(GameMode.DefaultKnockbackEffect);
            bool IsInAir = CachedCharacter.MovementComponent.r_IsInAir;
            Vector2 KnockbackVel = IsInAir ? HitData.InAirKnockback : HitData.Knockback;
            if (WasBlocking)
            {
                KnockbackVel = HitData.BlockedKnockback;
            }
            KnockbackEffect.r_KnockbackVelocity = new FVector2(KnockbackSign * KnockbackVel.x, KnockbackVel.y);
            KnockbackEffect.SetDurationFrames(HitStunFrames);
            KnockbackEffect.KnockbackInstigator = AttackSource.GetAssociatedActor();

            if (HitData.CameraShakeOverride)
            {
                GameMode.MainGameCamera.StartCameraShake(HitData.CameraShakeOverride);
            }
        
            CachedCharacter.EffectManagerComponent.ApplyEffect(KnockbackEffect);
            CachedCharacter.EffectManagerComponent.ApplyEffect(HitFreeze);
            if (HitstunEffect) CachedCharacter.EffectManagerComponent.ApplyEffect(HitstunEffect);
        
            r_OnCharacterWasHit?.Invoke(HitData);
            return WasBlocking;
        }
        #endregion override functions

        public void ResetHealthTraining()
        {
            OnTrainingHealthReset?.Invoke();
            r_Health = MaxHealth;
        }

        protected override DamageableStateHolder InitializeDamageableState()
        {
            return new CharacterDamageableStateHolder();
        }

        public override void WriteState(EHStateWriter Writer)
        {
            base.WriteState(Writer);
            // Gura's trident and Ina's portals subscribe to this during a match
            Writer.WriteEvent(r_OnCharacterWasHit, "OnCharacterWasHit");
        }

        public override void ReadState(EHStateReader Reader)
        {
            base.ReadState(Reader);
            r_OnCharacterWasHit = Reader.ReadEvent<UnityAction<FHitData>>();
        }

        // Legacy holder path. Not used while UsesBinaryState is true; removed when the migration is finished
        public override EHStateHolder SaveStateHolder()
        {
            base.SaveStateHolder();
            characterDamageStateHolder.OnCharacterWasHit = r_OnCharacterWasHit;
            return characterDamageStateHolder;
        }

        public override void LoadStateHolder(EHStateHolder ReloadedState)
        {
            base.LoadStateHolder(ReloadedState);
            characterDamageStateHolder = damageStateHolder as CharacterDamageableStateHolder;
            r_OnCharacterWasHit = characterDamageStateHolder.OnCharacterWasHit;
        }
    }
}