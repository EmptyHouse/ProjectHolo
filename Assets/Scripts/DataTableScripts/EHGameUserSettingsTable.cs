using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.DataTables
{
    [CreateAssetMenu(fileName = "GameUserSettingTable", menuName = "ScriptableObjects/DataTables/GameUserSettings", order = 1)]
    public class EHGameUserSettingsTable : EHDataTable<EHGameUserSettingRow>
    {
        // public EHSettingsSave GetDefaultSettingsList()
        // {
        //     List<EHSettingsSave> SettingsValue = new List<EHSettingsSave>();
        //     foreach (EHGameUserSettingRow UserSettingRow in Rows)
        //     {
        //         SettingsValue.Add(new EHSettingsSave()
        //         {
        //             SettingId = UserSettingRow.Id,
        //             IntValue = UserSettingRow.DefaultInt,
        //         });
        //     }
        //
        //     return SettingsValue;
        // }
    }

    [System.Serializable]
    public class EHGameUserSettingRow : EHTableRow
    {
        public string SettingName;
        public string SettingDescription;
        public ESettingType SettingType;
        public int DefaultInt;
        public int MinIntValue;
        public int MaxIntValue;
    }

}
