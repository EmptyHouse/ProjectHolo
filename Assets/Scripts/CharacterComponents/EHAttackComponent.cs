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
public class EHAttackComponent : EHBaseActorComponent
{
    // Callback whenever our character has initiated an attack
    public UnityAction OnAttackEvent;
    // The draw orders for our characters upon getting and receiving hits
    private const int AttackDrawOrder = 2;
    
    #region member variables
    [SerializeField, Tooltip("Our default hit data if there is no animation attached to our attack")]
    private FHitData DefaultHitData;
    private EHCharacterAttackTable CachedAttackTable;
    private EHCharacterAnimator CharacterAnimator;
    private EHHitboxComponent HitboxComponent;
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
        CachedAttackTable.GetHitDataFromAnimationId(CharacterAnimator.GetCurrentAnimationId(), out outHitData);
    }

    public void SetCharacterAttackTable(EHCharacterAttackTable AttackTable)
    {
        CachedAttackTable = AttackTable;
    }

    protected virtual void OnAttack(EHHitboxComponent HitboxComponent, EHHitboxComponent OtherHitboxComponent)
    {
        if (OtherHitboxComponent.DamageableComponent)
        {
            CharacterAnimator.SetDrawOrder(AttackDrawOrder);
            GetHitDataFromCurrentAnimation(out FHitData CharacterHitData);
            OtherHitboxComponent.DamageableComponent.TakeDamage(this, CharacterHitData);
        }
    }
}