using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHMovementComponent : MonoBehaviour, ITickable
{
    [HideInInspector]
    public int AnimHorizontalSpeed;
    public int HorizontalAcceleration;
    public int VerticalAcceleration;

    public void Tick()
    {

    }
}
