using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo.Animation;
using EmptyHouseGames.ProjectHolo.Audio;
using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.Library;
using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.DataTables
{
    [CreateAssetMenu(fileName = "CharacterTable", menuName = "ScriptableObjects/CharacterTable", order = 1)]
    public class EHCharacterTable : EHDataTable<EHCharacterData>
    {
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

        public static string GetCharacterIdByCharacterType(ECharacterType CharacterType)
        {
            switch (CharacterType)
            {
                case ECharacterType.Gura: return "gura";
                case ECharacterType.Ina: return "ina";
                case ECharacterType.Kiara: return "kiara";
                default:
                    Debug.LogWarning($"CharacterType Not Setup {CharacterType.ToString()}");
                    return null;
            } 
        }
    }

    [System.Serializable]
    public class EHCharacterData  : EHTableRow
    {
        public FText CharacterName;
        public EHCharacterStats CharacterStats;
        public bool IsLocked;
        public EHPlayableCharacter CharacterToLoad;
        public EHCharacterAttackTable CharacterAttackTable;
        public Sprite CharacterIcon;
        public Sprite CharacterSelectImage;
        public Sprite MatchIntroPortrait;
        public EHAudioSoundFX CharacterSelectAudio;
        public List<Texture2D> ColorPalettes;
        public List<EHCharacterCommandData> CharacterCommandList;
    }

    [System.Serializable]
    public class EHCharacterCommandData
    {
        public string CommandName;
        public Sprite CommandIcons;
        public Sprite CommandImage;
        public EHState State;
    }

    [System.Serializable]
    public class EHColorPaletteData
    {
        public EHAudioSoundFX OverrideCharacterSelect;
        public Texture2D ColorPalette;
    }

    [System.Serializable]
    public class EHCharacterStats
    {
        public int MaxHealth = 10000;
    }
}