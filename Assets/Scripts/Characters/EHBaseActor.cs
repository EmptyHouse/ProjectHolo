using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(EHCharacterAnimator))]
public class EHBaseActor : MonoBehaviour
{
    public float ActorTimeScale { get; private set; } = 1f;
    public float ActorDeltaTime { get { return EHTime.DeltaTime * ActorTimeScale; } }
    public EHCharacterAnimator CharacterAnimator { get; private set; }

    #region monobehaviour methods
    protected virtual void Awake()
    {
        CharacterAnimator = GetComponent<EHCharacterAnimator>();
    }
    #endregion monobehaviour methods

    public void SetActorTimeScale(float ActorTimeScale)
    {
        this.ActorTimeScale = ActorTimeScale;
    }
}