using EmptyHouseGames.ProjectHolo;
using UnityEngine;
using UnityEngine.Events;

public enum EAttackType : byte
{
    Normal,
    Launcher,
    Grab,
    KnockDown,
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
    protected EHCharacterAttackTable CachedAttackTable;
    protected EHCharacterAnimator CharacterAnimator;
    protected EHHitboxComponent HitboxComponent;
    #endregion member variables
    
    #region monobehaviour methods
    protected override void Awake()
    {
        base.Awake();
        HitboxComponent = GetComponent<EHHitboxComponent>();
        HitboxComponent.OnHitboxEntered += OnAttack;
        CharacterAnimator = GetComponent<EHCharacterAnimator>();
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
    
    protected virtual void OnAttack(EHHitbox Hitbox, EHHitbox OtherHitbox)
    {
        EHHitboxComponent OtherHitboxComponent = OtherHitbox.CachedHitboxComponent;
        if (!OtherHitboxComponent.DamageableComponent) return;
        GetHitDataFromCurrentAnimation(out FHitData CharacterHitData);
        ApplyDamageToOpponent(OtherHitboxComponent.DamageableComponent, CharacterHitData);
        EHEffectManagerComponent EffectManager = AssociatedActor.EffectManagerComponent;
        EHHitFreezeEffect HitFreeze = ScriptableObject.CreateInstance<EHHitFreezeEffect>();
        HitFreeze.FramesRemainingForHitFreeze = CharacterHitData.HitFreezeFrames;
        EffectManager?.ApplyEffect(HitFreeze);

        FVector2 HitPosition = Hitbox.GetOverlappingPoint(OtherHitbox);
        EHHitFX PrefabHitFX = CachedAttackTable != null ? CachedAttackTable.HitConfirmFX : DefaultHitFX;
        EHHitFX hitFX = AssociatedActor.SpawnActor(PrefabHitFX, HitPosition);
        hitFX?.StartHitFX(EHitFXType.HitConfirm);

    }

    public virtual void ApplyDamageToOpponent(EHDamageableComponent DamageComponent, FHitData CharacterHitData)
    {
        DamageComponent.TakeDamage(this, CharacterHitData);
    }
}