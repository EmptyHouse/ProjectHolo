using System.Collections;
using System.Collections.Generic;
using UnityEngine;


[CreateAssetMenu(fileName = "GameUserSettingTable", menuName = "ScriptableObjects/DataTables/GameUserSettings", order = 1)]
public class EHGameUserSettingsTable : EHDataTable<EHGameUserSettingRow>
{
    public List<EHSettingValue> GetDefaultSettingsList()
    {
        List<EHSettingValue> SettingsValue = new List<EHSettingValue>();
        foreach (EHGameUserSettingRow UserSettingRow in Rows)
        {
            SettingsValue.Add(new EHSettingValue()
            {
                SettingId = UserSettingRow.Id,
                IntValue = UserSettingRow.DefaultInt,
            });
        }

        return SettingsValue;
    }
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
