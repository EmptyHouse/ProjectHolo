using System;
using System.Collections;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo.DataTables;
using EmptyHouseGames.ProjectHolo.Managers;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace EmptyHouseGames.ProjectHolo.UI.Game
{
    public class EHMatchIntroCharFrame : MonoBehaviour
    {
        public bool IsPlayer2;
    
        [SerializeField]
        private Image CharacterPortrait;
        [SerializeField]
        private EHLocalizedTextComponent CharacterNameText;

        private void OnValidate()
        {
            CharacterPortrait.rectTransform.localScale = new Vector3(IsPlayer2 ? -1 : 1, 1, 1);
        }

        public void SetCharacterData(string CharacterId)
        {
            EHCharacterData CharacterData = EHGameInstance.Instance.DataTableManager.GetCharacterDataById(CharacterId);
            if (CharacterData == null) return;
        
            CharacterPortrait.sprite = CharacterData.MatchIntroPortrait;
            CharacterNameText.SetText(CharacterData.CharacterName);
        }
    }
}

