using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class EHDataTableManager : EHBaseGameManager
{
    [SerializeField]
    private EHCharacterTable CharacterDataTable;

    public override void Initialize()
    {
        base.Initialize();
        if (CharacterDataTable != null)
        {
            CharacterDataTable.InitializeTable();
        }
        else
        {
            Debug.LogWarning("Character Data Table is Null");
        }
    }

    public EHCharacterTable GetCharacterDataTable()
    {
        return CharacterDataTable;
    }

    public EHCharacterData GetCharacterDataById(string CharacterId)
    {
        return CharacterDataTable.FindRow(CharacterId);
    }
}
