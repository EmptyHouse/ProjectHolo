using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(EHCharacterAnimator))]
public class EHBaseCharacter : MonoBehaviour
{
    private const int FLOAT_CONVERSION = 1000;
    public Vector2Int CharacterPosition
    {
        get { return cachedCharacterPosition;}
        set { cachedCharacterPosition = value; this.transform.position = new Vector3(value.x, value.y, 0) / FLOAT_CONVERSION; }
    }
    private Vector2Int cachedCharacterPosition;
    public EHCharacterAnimator CharacterAnimator { get; private set; }

    #region monobehaviour methods
    protected virtual void Awake()
    {
        CharacterAnimator = GetComponent<EHCharacterAnimator>();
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
