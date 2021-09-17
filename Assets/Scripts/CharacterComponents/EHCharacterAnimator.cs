using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHCharacterAnimator : MonoBehaviour
{
    private EHPlayableCharacter PlayableCharacter;

    #region monobehaviour methods
    private void Awake()
    {
        PlayableCharacter = GetComponent<EHPlayableCharacter>();
    }

    private void Update()
    {
        
    }
    #endregion monobehaviour methods
}
