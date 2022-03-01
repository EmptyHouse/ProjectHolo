using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class EHCharacterAttackComponent : EHAttackComponent
{
    
    private class CharacterAttackState : EHStateHolder
    {
        
    }
    [Header("Grabbing")]
    [Tooltip("The pivot point where we will hold grabbed opponents")]
    public Transform GrabPivot;
    // This will be active during the duration of our grab interaction with the opponent
    public bool AnimIsGrabbing;
    

    #region override methods
    protected override void OnAttack(EHHitboxComponent HitboxComponent, EHHitboxComponent OtherHitboxComponent)
    {
        base.OnAttack(HitboxComponent, OtherHitboxComponent);
        // May want to consider moving this value to be persisted between children so we don't always have to call this function multiple times
        GetHitDataFromCurrentAnimation(out FHitData CharacterHitData);
        AssociatedActor.ApplyHitFreeze(CharacterHitData.HitFreezeFrames);
        if (CharacterHitData.AttackType == EAttackType.Grab)
        {
            if (OtherHitboxComponent.DamageableComponent is EHCharacterDamageableComponent EnemyDamageComponent)
            {
                GrabSuccess(EnemyDamageComponent);
            }
        }
    }
    #endregion override methods
    
    #region grabbing methods

    private void GrabSuccess(EHCharacterDamageableComponent OtherDamagedCharacter)
    {
        OtherDamagedCharacter.SetActorPosition(GrabPivot.position);
    }
    #endregion grabbing methods
}
