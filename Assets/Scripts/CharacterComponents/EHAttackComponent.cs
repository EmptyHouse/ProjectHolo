using EmptyHouseGames.ProjectHolo;
using UnityEngine;
using UnityEngine.Events;

public enum EAttackType : byte
{
    Normal = 0,
    Launcher = 1,
    Grab = 2,
    KnockDown = 3,
    Grounded = 4, // Only hits Grounded opponents
    NoHitstun = 5,
}

[RequireComponent(typeof(EHHitboxComponent))]
public class EHAttackComponent : EHActorComponent
{
    [SerializeField]
    protected EHHitFX DefaultHitFX;
    // Callback whenever our character has initiated an attack
    public UnityAction OnAttackEvent;
    // The draw orders for our characters upon getting and receiving hits
    #region member variables
    [SerializeField, Tooltip("Our default hit data if there is no animation attached to our attack")]
    protected FHitData DefaultHitData;
    public EHCharacterAttackTable CachedAttackTable { get; protected set; }
    protected EHStateMachine CharacterAnimator;
    protected EHHitboxComponent HitboxComponent;
    #endregion member variables
    
    #region monobehaviour methods
    protected override void Awake()
    {
        base.Awake();
        HitboxComponent = GetComponent<EHHitboxComponent>();
        HitboxComponent.OnHitboxEntered += OnHitboxEntered;
        CharacterAnimator = GetComponent<EHStateMachine>();
    }
    #endregion monobehaiour methods

    protected void GetHitDataFromCurrentAnimation(out FHitData outHitData)
    {
        if (CachedAttackTable == null)
        {
            outHitData = DefaultHitData;
            return;
        }

        AnimatorStateInfo StateInfo;
        CharacterAnimator.GetCurrentAnimationStateInfo(out StateInfo);
        CachedAttackTable.GetHitDataFromAnimationId(StateInfo.shortNameHash, StateInfo.normalizedTime, out outHitData);
    }

    public void SetCharacterAttackTable(EHCharacterAttackTable AttackTable)
    {
        CachedAttackTable = AttackTable;
    }

    private void OnHitboxEntered(EHHitbox Hitbox, EHHitbox OtherHitbox)
    {
        if (OtherHitbox.CachedHitboxComponent.GetActorOwner() == GetActorOwner()) return;
        OnAttack(Hitbox, OtherHitbox);
    }

    protected virtual bool OnAttack(EHHitbox Hitbox, EHHitbox OtherHitbox)
    {
        EHHitboxComponent OtherHitboxComponent = OtherHitbox.CachedHitboxComponent;
        if (!OtherHitboxComponent.DamageableComponent) return false;
        GetHitDataFromCurrentAnimation(out FHitData CharacterHitData);
        bool WasBlocked = ApplyDamageToOpponent(OtherHitboxComponent.DamageableComponent, ref CharacterHitData, out bool WasHitIgnored);
        if (WasHitIgnored) return false;
        
        EHEffectManagerComponent EffectManager = AssociatedActor.EffectManagerComponent;
        EHHitFreezeEffect HitFreeze = ScriptableObject.CreateInstance<EHHitFreezeEffect>();
        HitFreeze.SetDurationFrames(CharacterHitData.HitFreezeFrames);
        EffectManager?.ApplyEffect(HitFreeze);

        FVector2 HitPosition = Hitbox.GetOverlappingPoint(OtherHitbox);
        EHHitFX PrefabHitFX = CachedAttackTable ? CachedAttackTable.HitConfirmFX : DefaultHitFX;
        EHHitFX hitFX = AssociatedActor.SpawnActor(PrefabHitFX, HitPosition);
        hitFX?.StartHitFX(WasBlocked ? EHitFXType.HitBlocked : EHitFXType.HitConfirm);
        
        OnAttackEvent?.Invoke();
        return !WasBlocked;
    }

    public virtual bool ApplyDamageToOpponent(EHDamageableComponent DamageComponent, ref FHitData CharacterHitData, out bool WasHitIgnored)
    {
        WasHitIgnored = false;
        EHActor Owner = GetActorOwner();
        if (Owner is EHPlayableCharacter CharacterOwner)
        {
            int ComboCount = CharacterOwner.CharacterController.PlayerState.ComboData.ComboCount;
            CharacterHitData.Damage = (int)(EHGameInstance.Instance.GetScaledDamageAtIndex(ComboCount) * CharacterHitData.Damage);
        }
        return DamageComponent.TakeDamage(this, ref CharacterHitData, out WasHitIgnored);
    }

    public void SetDefaultHitData(FHitData HitData)
    {
        DefaultHitData = HitData;
    }
}