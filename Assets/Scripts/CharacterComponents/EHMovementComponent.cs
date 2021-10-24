using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHMovementComponent : MonoBehaviour, ITickable
{
    [HideInInspector]
    // Indicates the desired horizontal speed of our character
    public float AnimHorizontalSpeed = 0;
    [HideInInspector]
    // Indicates the desired Vertical speed of our character
    public float AnimVerticalSpeed = 0;
    [HideInInspector]
    // Indicates that our movement is locked to our animation
    public bool AnimLockedMovement = false;
    public float HorizontalAcceleration;
    public float VerticalAcceleration;

    private 
    public void Tick()
    {

    }

    public void SetHorizontalInput(int HorizontalInput)
    {

    }

    // Event that will 
    public void OnJump()
    {

    }
}
