using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHDataTableManager : EHBaseGameManager
{
    [SerializeField]
    private EHCharacterTable CharacterDataTable;



    public override void Initialize(EHGameConfig gameConfig)
    {
        base.Initialize(gameConfig);
        if (CharacterDataTable != null)
        {
            CharacterDataTable.IntializeTable();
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
}
