using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using EmptyHouseGames.ProjectHolo;
using UnityEngine.SocialPlatforms;


/// <summary>
/// This will be a component that is attached to an EHActor. This will give us access to time scale and other components attached to
/// the Actor
/// </summary>
[RequireComponent(typeof(EHBaseActor))]
public abstract class EHBaseActorComponent : MonoBehaviour
{
    // The associated actor. 
    protected EHBaseActor AssociatedActor;
    public float ActorDeltaTime { get { return AssociatedActor.r_ActorDeltaTime; } }
    public float ActorTimeScale { get { return AssociatedActor.r_ActorTimeScale;} }

    #region monobehaviour methods
    protected virtual void Awake()
    {
        AssociatedActor = GetComponent<EHBaseActor>();
        if (AssociatedActor == null)
        {
            Debug.LogWarning("Component Missing Type Actor");
        }
    }
    #endregion monobehaivour methods

    public void SetActorPosition(FVector2 NewPosition)
    {
        AssociatedActor.r_Position = NewPosition;
    }

    public FVector2 GetActorPosition()
    {
        return AssociatedActor.r_Position;
    }

    public FVector2 GetActorLocalScale()
    {
        return AssociatedActor.r_Scale;
    }

    public void SetActorLocalScale(FVector2 LocalScale)
    {
        AssociatedActor.r_Scale = LocalScale;
    }

    public void SetActorZRotation(float ZDegrees)
    {
        AssociatedActor.r_ZRotation = ZDegrees;
    }

    public float GetActorZRotation()
    {
        return AssociatedActor.r_ZRotation;
    }
    
    public void SetActorTimeScale(float ActorTimeScale)
    {
        AssociatedActor.SetActorTimeScale(ActorTimeScale);
    }
}
