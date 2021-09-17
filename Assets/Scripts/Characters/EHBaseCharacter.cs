using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHBaseCharacter : MonoBehaviour
{
    protected Animator CharacterAnimator;

    #region monobehaviour methods
    protected virtual void Awake()
    {
        CharacterAnimator = GetComponent<Animator>();
    }
    #endregion monobehaviour methods
}

[System.Serializable]
public struct FCharacterData
{
    public string CharacterId;
    public string CharacterName;
    public EHBaseCharacter CharacterToLoad;
}
