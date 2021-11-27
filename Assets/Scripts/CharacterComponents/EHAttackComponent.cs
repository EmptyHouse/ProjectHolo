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
public class EHAttackComponent : MonoBehaviour
{
    public FHitData HitData;
    private EHCharacterAnimator CharacterAnimator;
    private EHHitboxComponent HitboxComponent;
    
    #region monobehaviour methods
    private void Awake()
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
            OtherHitboxComponent.DamageableComponent.TakeDamage(HitData);
        }
    }

    private void GetAttackDataFromAnimation()
    {

    }
}