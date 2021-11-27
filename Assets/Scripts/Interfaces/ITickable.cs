using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// All objects that will be ticked every frame will need to extend ITickable. This is especially important for all in game objects and HUD references.
/// They will need to all be ticked in the same order among everyone's machine
/// </summary>
public interface ITickable
{
    public void Tick();
    public MonoBehaviour BaseBehaviour { get; }
}
