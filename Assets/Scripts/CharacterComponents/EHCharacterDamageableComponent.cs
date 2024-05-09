using System;
using UnityEngine;
using EmptyHouseGames.ProjectHolo;
using UnityEngine.Events;

public class EHCharacterDamageableComponent : EHDamageableComponent
{
    public UnityAction<FHitData> OnCharacterHitEarly; // Should be used primarily for AI controllers
    public UnityAction<FHitData> OnCharacterWasHit;
    
    public enum EHitStunType
    {
        None,
        HitStun,
        ShieldStun,
        Grab,
        Knockdown,
    }

    public class EHCharacterDamageableState : EHDamageableState
    {
        public int RegenHealth;//The health that can be regenerated over time. 
        public int HitstunEndFrame = -1;
        public int ShieldStunFrames = -1;
        public EHitStunType HitStunType = EHitStunType.None;
    }

    // Mark this value true if we can block
    [HideInInspector]
    public bool AnimCanBlock = false;
    
    protected EHCharacterDamageableState CharacterDamageState;
    protected EHPlayableCharacter CachedCharacter;

    // Make sure these are added to save state if this workstata
    private bool HitFromLeft = false;
    private EHCharacterInputComponent InputComponent;

    protected override void Awake()
    {
        base.Awake();
        InputComponent = GetComponent<EHCharacterInputComponent>();
        CharacterDamageState = (EHCharacterDamageableState)damageState;
        CachedCharacter = (EHPlayableCharacter) AssociatedActor;
        if (CachedCharacter != null)
        {
            EHCharacterStats Stats =
                EHGameInstance.Instance.DataTableManager.GetCharacterDataById(CachedCharacter.GetCharacterId()).CharacterStats;
            MaxHealth = Stats.MaxHealth;
            Health = MaxHealth;
        }
    }

    public MonoBehaviour BaseBehaviour => this;

    #region override functions
    public override bool TakeDamage(EHAttackComponent AttackSource,  ref FHitData HitData)
    {
        // AssociatedActor.ApplyHitFreeze(HitData.HitFreezeFrames);
        OnCharacterHitEarly?.Invoke(HitData);// Primarily used for AI to determine if they should block or not
        // Apply hitstun
        HitFromLeft = AttackSource.GetActorPosition().X - GetActorPosition().X < 0;
        bool WasBlocking = false;
        if (AnimCanBlock)
        {
            FVector2Int InputDirection = InputComponent.GetInputDirection();
            WasBlocking = ((HitFromLeft ? -1 : 1) * InputDirection.X) < 0;
            WasBlocking = WasBlocking && (HitData.AttackHeight != EAttackHeight.Low || InputDirection.Y < 0);
        }
        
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
        
        EHHitFreezeEffect HitFreeze = ScriptableObject.CreateInstance<EHHitFreezeEffect>();
        HitFreeze.SetDurationFrames(HitData.HitFreezeFrames);
        HitFreeze.ShakeCharacter = !WasBlocking;

        if (!WasBlocking)
        {
            base.TakeDamage(AttackSource, ref HitData);
        }
        else
        {
            // Apply chip damage
            if (Health < MaxHealth)
            {
                int NewDamage = (int)(HitData.Damage * 0.05f);
                if (Health - NewDamage <= 0)
                {
                    NewDamage = Health - 1;
                }

                HitData.Damage = NewDamage;
                base.TakeDamage(AttackSource, ref HitData);
            }
        }
        
        
        // Incrementing Both Player's meters
        EHPlayerState ThisCharacterPlayerState = CachedCharacter.CharacterController.PlayerState;
        ThisCharacterPlayerState.IncrementMeter(HitData.Damage, WasBlocking ? EMeterType.BlockedHit : EMeterType.WasHit);
        
        EHActor SourceOwner = AttackSource.GetActorOwner();
        if (SourceOwner != null && SourceOwner is EHPlayableCharacter Character)
        {
            Character.CharacterController.PlayerState.IncrementMeter(HitData.Damage, WasBlocking ? EMeterType.HitBlocked : EMeterType.HitConfirm);
            if (WasCharacterCountered)
            {
                Character.CharacterController.PlayerState.OnEventNotice?.Invoke(EEventNoticeType.Counter);
            }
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
        float KnockbackSign = Mathf.Sign(GetActorPosition().X - SourceOwner.r_Position.X);
        EHHitstunEffect HitstunEffect = ScriptableObject.CreateInstance<EHHitstunEffect>();
        HitstunEffect.SetDurationFrames(HitStunFrames);
        HitstunEffect.HitData = HitData;
        HitstunEffect.HitStunType = WasBlocking ? EHitStunType.ShieldStun : EHitStunType.HitStun;
        HitstunEffect.WasBlocked = WasBlocking;
        EHKnockbackEffect KnockbackEffect = ScriptableObject.CreateInstance<EHKnockbackEffect>();
        bool IsInAir = CachedCharacter.MovementComponent.r_IsInAir;
        Vector2 KnockbackVel = IsInAir ? HitData.InAirKnockback : HitData.Knockback;
        if (WasBlocking)
        {
            KnockbackVel = HitData.BlockedKnockback;
        }
        KnockbackEffect.KnockbackVelocity = new FVector2(KnockbackSign * KnockbackVel.x, KnockbackVel.y);
        KnockbackEffect.SetDurationFrames(HitStunFrames);
        KnockbackEffect.KnockbackInstigator = AttackSource.GetAssociatedActor();
        
        CachedCharacter.EffectManagerComponent.ApplyEffect(KnockbackEffect);
        CachedCharacter.EffectManagerComponent.ApplyEffect(HitFreeze);
        CachedCharacter.EffectManagerComponent.ApplyEffect(HitstunEffect);
        OnCharacterWasHit?.Invoke(HitData);
        return WasBlocking;
    }

    protected override EHDamageableState InitializeDamageableState()
    {
        return new EHCharacterDamageableState();
    }
    #endregion override functions

    public void ResetHealth()
    {
        Health = MaxHealth;
    }
}
