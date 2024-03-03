using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHMovementComponentBase : EHActorComponent, ITickable
{
    #region const variables
    public readonly int Anim_IsInAir = Animator.StringToHash("IsInAir");
    #endregion
    
    public bool r_IsInAir { get; private set; }
    
    public void Tick()
    {
        float YPosition = GetActorPosition().Y;
        if (r_IsInAir != YPosition > 0f)
        {
            r_IsInAir = YPosition > 0f;
            AssociatedActor.CharacterAnimator?.SetBool(Anim_IsInAir, r_IsInAir);
        }
    }

    public MonoBehaviour BaseBehaviour => this;
}
