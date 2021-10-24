using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHPlayableCharacter : EHBaseCharacter
{
    protected float ActorTimeScale {get; private set;}
    public EHBaseController CharacterController { get; private set; }

    protected override void Awake()
    {
        base.Awake();
        SetActorTimeScale(1f);
    }
    
    //
    public void PossessCharacter(EHBaseController CharacterController)
    {
        this.CharacterController = CharacterController;
    }

    //
    public void SetActorTimeScale(float TimeScale)
    {
        this.ActorTimeScale = TimeScale;
    }

    //
    public float GetTimeScale()
    {
        return ActorTimeScale * EHTime.DeltaTime;
    }
}
