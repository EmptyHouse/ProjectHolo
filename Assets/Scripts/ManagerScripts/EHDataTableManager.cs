using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class EHDataTableManager : EHBaseGameManager
{
    [SerializeField] private EHCharacterTable CharacterDataTable;

    [SerializeField] private EHWorldTable WorldDataTable;
    
    [SerializeField] private EHGameModeTable GameModeTable;

    [SerializeField] private EHGameUserSettingsTable UserSettingTable;

    [SerializeField] private EHInputBindingTable InputBindingTable;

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

        if (WorldDataTable != null)
        {
            WorldDataTable.InitializeTable();
        }
        else
        {
            Debug.LogWarning("World Data Table is NULL");
        }
    }

    public EHCharacterTable GetCharacterDataTable() => CharacterDataTable;

    public EHCharacterData GetCharacterDataById(string CharacterId) => CharacterDataTable.FindRow(CharacterId);

    public EHWorldTable GetWorldDataTable() => WorldDataTable;

    public EHWorldDataRow GetWorldDataById(string WorldId) => WorldDataTable.FindRow(WorldId);

    public EHGameModeTable GetGameModeDataTable() => GameModeTable;

    public EHGameModeDataRow GetGameModeSceneFromId(string GameModeId) => GameModeTable.FindRow(GameModeId);

    public EHGameUserSettingsTable GetGameUserSettingsTable() => UserSettingTable;

    public EHGameUserSettingRow GetUserSettingByRow(string UserSettingId) => UserSettingTable.FindRow(UserSettingId);

    public EHInputBindingTable GetInputBindingTable() => InputBindingTable;
}
