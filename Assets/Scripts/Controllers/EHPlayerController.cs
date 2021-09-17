using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHPlayerController : MonoBehaviour
{
    public enum EButtonInput
    {
        Light, Medium, Heavy, Special, Grab, Dash, Size,
    }

    public enum EDirectionalInput
    {
        Up, Down, Left, Right, Size
    }
}


public struct EHPlayerInput
{
    public ushort ButtonInput;
    public byte DirectionalInput;
}
