using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHBaseActorComponent : MonoBehaviour
{
    protected EHBaseActor AssociatedActor;
    #region monobehaviour methods
    protected virtual void Awake()
    {
        AssociatedActor = GetComponent<EHBaseActor>();
    }
    #endregion monobehaivour methods

    public float GetActorDeltaTime()
    {
        return AssociatedActor.ActorDeltaTime;
    }
}
