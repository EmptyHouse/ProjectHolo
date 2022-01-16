using UnityEngine;
using UnityEngine.Events;

public enum EAttackType
{
    Normal,
    Launcher,
    Grab,
    KnockDown,
}

[RequireComponent(typeof(EHHitboxComponent))]
public class EHAttackComponent : EHBaseActorComponent
{
    public UnityAction OnAttackEvent;
    private const int AttackDrawOrder = 2;// The draw orders for our characters upon getting and receiving hits

    [SerializeField, Tooltip("Our default hit data if there is no animation attached to our attack")]
    private FHitData DefaultHitData;
    private EHCharacterAttackTable CachedAttackTable;
    private EHCharacterAnimator CharacterAnimator;
    private EHHitboxComponent HitboxComponent;
    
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

    public virtual void OnAttack(EHHitboxComponent HitboxComponent, EHHitboxComponent OtherHitboxComponent)
    {
        if (OtherHitboxComponent.DamageableComponent)
        {
            CharacterAnimator.SetDrawOrder(AttackDrawOrder);
            GetHitDataFromCurrentAnimation(out FHitData CharacterHitData);
            OtherHitboxComponent.DamageableComponent.TakeDamage(this, CharacterHitData);
        }
    }
}