using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;


namespace EmptyHouseGames.ProjectHolo.UI
{
    public class EHPlayerUI : MonoBehaviour
    {
        [SerializeField]
        private Image CharacterPortrait;
        [SerializeField]
        private Text CharacterName;
        [SerializeField]
        private string CachedCharacterId;


        private void Awake()
        {
            
        }

        private void Start()
        {
            SetupCharacterUI(CachedCharacterId);
        }

        public void SetupCharacterUI(string CharacterId)
        {
            this.CachedCharacterId = CharacterId;
            EHCharacterData CharacterData = EHGameInstance.Instance.DataTableManager.GetCharacterDataById(CharacterId);
            if (CharacterId == null)
            {
                Debug.LogWarning("Invalid Character Data. Not Found: " + CharacterId);
                return;
            }
            CharacterPortrait.sprite = CharacterData.CharacterIcon;
            CharacterName.text = CharacterData.CharacterName;
        }
    }
}

