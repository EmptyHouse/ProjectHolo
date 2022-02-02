using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHCharacterAttackComponent : EHAttackComponent
{
    #region override methods
    protected override void OnAttack(EHHitboxComponent HitboxComponent, EHHitboxComponent OtherHitboxComponent)
    {
        base.OnAttack(HitboxComponent, OtherHitboxComponent);
        // May want to consider moving this value to be persisted between children so we don't always have to call this function multiple times
        GetHitDataFromCurrentAnimation(out FHitData CharacterHitData);
        AssociatedActor.ApplyHitFreeze(CharacterHitData.HitFreezeFrames);
    }
    #endregion override methods
}
