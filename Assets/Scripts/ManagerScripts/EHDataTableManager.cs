using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHDataTableManager : EHBaseGameManager
{
    public EHCharacterAttackTable[] AttackDataTableList;



    public override void Initialize(EHGameConfig gameConfig)
    {
        base.Initialize(gameConfig);
        foreach (EHCharacterAttackTable AttackTable in AttackDataTableList) { AttackTable.IntializeTable();  }
    }
    #region attack table methods
    #endregion attack table methods
}
