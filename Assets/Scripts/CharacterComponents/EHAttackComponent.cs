using System.Collections;
using System.Collections.Generic;
using UnityEngine;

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
    private const int AttackDrawOrder = 2;// The draw orders for our characters upon getting and receiving hits

    [SerializeField]
    private FHitData HitData;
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
            outHitData = HitData;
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
            OtherHitboxComponent.DamageableComponent.TakeDamage(CharacterHitData);
        }
    }
}