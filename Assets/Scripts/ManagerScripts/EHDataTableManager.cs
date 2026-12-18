using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.DataTables;

using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.Managers
{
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

        public EHCharacterData GetCharacterDataByCharacterType(ECharacterType CharacterType)
        {
            string CharacterId = EHCharacterTable.GetCharacterIdByCharacterType(CharacterType);
            return GetCharacterDataById(CharacterId);
        }

        public EHWorldTable GetWorldDataTable() => WorldDataTable;

        public EHWorldDataRow GetWorldDataById(string WorldId) => WorldDataTable.FindRow(WorldId);

        public EHGameModeTable GetGameModeDataTable() => GameModeTable;

        public EHGameModeDataRow GetGameModeSceneFromId(EGameModeType GameModeType) => GameModeTable.FindRow(GetRowIdFromGameModeType(GameModeType));

        public EHGameUserSettingsTable GetGameUserSettingsTable() => UserSettingTable;

        public EHGameUserSettingRow GetUserSettingByRow(string UserSettingId) => UserSettingTable.FindRow(UserSettingId);

        public EHInputBindingTable GetInputBindingTable() => InputBindingTable;

        private string GetRowIdFromGameModeType(EGameModeType GameModeType)
        {
            switch (GameModeType)
            {
                case EGameModeType.Local: return "local";
                case EGameModeType.Training: return "training";
                case EGameModeType.Networked: return "networked";
                case EGameModeType.Replay: return "replay";
                default: return null;
            }
        }
    }
}