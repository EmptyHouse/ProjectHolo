using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum EAttackType
{
    Normal,
    Launcher,
    Grab,
}

[RequireComponent(typeof(EHHitboxComponent))]
public class EHAttackComponent : EHBaseActorComponent
{
    private const int AttackDrawOrder = 2;// The draw orders for our characters upon getting and receiving hits

    public FHitData HitData;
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

    public void OnAttack(EHHitboxComponent HitboxComponent, EHHitboxComponent OtherHitboxComponent)
    {
        if (OtherHitboxComponent.DamageableComponent)
        {
            CharacterAnimator.SetDrawOrder(AttackDrawOrder);
            OtherHitboxComponent.DamageableComponent.TakeDamage(HitData);
        }
    }

    private void GetAttackDataFromAnimation()
    {

    }
}