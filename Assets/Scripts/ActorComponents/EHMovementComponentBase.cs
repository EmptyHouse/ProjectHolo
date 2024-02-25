using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHMovementComponentBase : EHActorComponent, ITickable
{
    public bool r_IsInAir { get; private set; }
    
    public void Tick()
    {
        float YPosition = GetActorPosition().Y;
        if (r_IsInAir != YPosition > 0f)
        {
            r_IsInAir = YPosition > 0f;
            if (!r_IsInAir)
            {
                
            }
        }
    }

    public MonoBehaviour BaseBehaviour => this;
}
