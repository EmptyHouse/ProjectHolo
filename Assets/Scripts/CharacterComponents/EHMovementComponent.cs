using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHMovementComponent : ITickable
{
    [HideInInspector]
    public float AnimHorizontalSpeed;

    public float HorizontalAcceleration;
    public float VerticalAcceleration;
    private float HorizontalSpeed;


}
