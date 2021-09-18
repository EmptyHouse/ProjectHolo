using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHAnimator : MonoBehaviour, ITickable
{
    public void Tick(EHPlayerInput PlayerInput)
    {

    }
}

[System.Serializable]
public class EHAnimationClip
{
    public string Name = "Clip";
    public bool bLoop = true;
    public int ClipDuration;

}

[System.Serializable]
public class EHAnimationFrame
{
    
}