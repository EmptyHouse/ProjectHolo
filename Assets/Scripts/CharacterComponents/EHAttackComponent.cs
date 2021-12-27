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
        HitboxComponent = GetComponent<EHHitboxComponent>();
        HitboxComponent.OnHitboxEntered += OnAttack;
        CharacterAnimator = GetComponent<EHCharacterAnimator>();
    }
    #endregion monobehaiour methods

    private void GetHitDataFromAnimation(int AnimationId, out FHitData outHitData)
    {
        if (CachedAttackTable == null)
        {
            outHitData = HitData;
        }
        CachedAttackTable.GetHitDataFromAnimationId(AnimationId, out outHitData);
    }

    public void SetCharacterAttackTable(EHCharacterAttackTable AttackTable)
    {
        CachedAttackTable = AttackTable;
    }

    public void OnAttack(EHHitboxComponent HitboxComponent, EHHitboxComponent OtherHitboxComponent)
    {
        if (OtherHitboxComponent.DamageableComponent)
        {
            GetHitDataFromAnimation(CharacterAnimator.GetCurrentAnimationId(), out FHitData CharacterHitData);
            CharacterAnimator.SetDrawOrder(AttackDrawOrder);
            CharacterAnimator.ApplyHitFreeze(CharacterHitData.HitFreezeFrames);
            OtherHitboxComponent.DamageableComponent.TakeDamage(CharacterHitData);
        }
    }
}