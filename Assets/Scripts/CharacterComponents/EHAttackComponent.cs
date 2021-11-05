using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(EHHitboxComponent))]
public class EHAttackComponent : MonoBehaviour
{
    public FHitData HitData;
    private EHHitboxComponent HitboxComponent;
    
    #region monobehaviour methods
    private void Awake()
    {
        HitboxComponent = GetComponent<EHHitboxComponent>();
        HitboxComponent.OnHitboxEntered += OnAttack;
    }
    #endregion monobehaiour methods

    public void OnAttack(EHHitboxComponent HitboxComponent, EHHitboxComponent OtherHitboxComponent)
    {
        if (OtherHitboxComponent.DamageableComponent)
        {
            OtherHitboxComponent.DamageableComponent.TakeDamage(HitData);
        }
    }
}

[System.Serializable]
public struct FHitData
{
    public int Damage;
    public EHVector2 Knockback;
    public int HitStunFrames;
}