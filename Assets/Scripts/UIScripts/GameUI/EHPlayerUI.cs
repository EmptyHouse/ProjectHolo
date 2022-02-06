using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;


namespace EmptyHouseGames.ProjectHolo.UI
{
    public class EHPlayerUI : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField]
        private Image CharacterPortrait;
        [SerializeField]
        private Text CharacterName;
        [SerializeField]
        private EHHealthBar HealthBarDisplay;
        [SerializeField] 
        private bool IsFlipped;
        
        private string CachedCharacterId;
        private RectTransform rectTransform;
        
        #region monobehaviour methods

        private void Awake()
        {
            rectTransform = GetComponent<RectTransform>();
        }

        private void OnValidate()
        {
            if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
            Vector3 LocalScale = IsFlipped ? new Vector3(-1, 1, 1) : Vector3.one;
            rectTransform.localScale = LocalScale;
            CharacterName.rectTransform.localScale = LocalScale;
            CharacterName.alignment = IsFlipped ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;

        }
        #endregion monobehaviour methods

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

