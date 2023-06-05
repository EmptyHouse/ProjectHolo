using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "CharacterTable", menuName = "ScriptableObjects/CharacterTable", order = 1)]
public class EHCharacterTable : EHDataTable<EHCharacterData>
{
    #region character ids
    public const string DebugLabrys = "labrys";
    public const string DebugYukari = "yukari";
    public const string Gura = "gura";
    public const string Ina = "ina";
    #endregion character ids
    
    public override void InitializeTable()
    {
        base.InitializeTable();
        foreach (var Row in Rows)
        {
            Row.CharacterAttackTable.InitializeTable();
        }
    }

    public EHCharacterAttackTable GetAttackTableFromCharacterId(string CharacterId)
    {
        EHCharacterData CharacterData = FindRow(CharacterId);
        if (CharacterData != null)
        {
            return CharacterData.CharacterAttackTable;
        }
        return null;
    }
}

[System.Serializable]
public class EHCharacterData  : EHTableRow
{
    public string CharacterName;
    public EHCharacterStats CharacterStats;
    public bool IsLocked;
    public EHPlayableCharacter CharacterToLoad;
    public EHCharacterAttackTable CharacterAttackTable;
    public Sprite CharacterIcon;
    public Sprite CharacterSelectImage;
    public Sprite MatchIntroPortrait;
    public List<Texture2D> ColorPalettes;
}

[System.Serializable]
public class EHCharacterStats
{
    public int MaxHealth = 10000;
}
