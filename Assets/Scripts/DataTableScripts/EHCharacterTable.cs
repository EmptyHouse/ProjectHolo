using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "CharacterTable", menuName = "ScriptableObjects/CharacterTable", order = 1)]
public class EHCharacterTable : EHDataTable<FCharacterData>
{
    
}

[System.Serializable]
public class FCharacterData  : EHTableRow
{
    public string CharacterId;
    public string CharacterName;
    public EHBaseCharacter CharacterToLoad;
}
