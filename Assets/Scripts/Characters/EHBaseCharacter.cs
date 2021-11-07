using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(EHCharacterAnimator))]
public class EHBaseCharacter : MonoBehaviour
{
    public EHCharacterAnimator CharacterAnimator { get; private set; }

    #region monobehaviour methods
    protected virtual void Awake()
    {
        CharacterAnimator = GetComponent<EHCharacterAnimator>();
    }
    #endregion monobehaviour methods
}