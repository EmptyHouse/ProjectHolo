using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "GameModeTable", menuName = "ScriptableObjects/GameModeTable", order = 1)]
public class EHGameModeTable : EHDataTable<EHGameModeDataRow>
{
    
}

[System.Serializable]
public class EHGameModeDataRow : EHTableRow
{
    public SceneField GameSceneToLoad;
}