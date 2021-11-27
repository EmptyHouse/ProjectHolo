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
        CharacterDataTable.IntializeTable();
    }

    public EHCharacterTable GetCharacterDataTable()
    {
        return CharacterDataTable;
    }
}
