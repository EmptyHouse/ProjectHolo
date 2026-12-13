using System;
using EmptyHouseGames.ProjectHolo.DataTables;
using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.UI.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;


namespace EmptyHouseGames.ProjectHolo.UI
{
    public class EHCharacterIcon : EHButton
    {
        [Header("UI Elements")]
        [SerializeField]
        private Image Image_CharacterPortrait;
        [SerializeField]
        private Image LockIcon;
        [SerializeField]
        private Image HighlightIcon;

        public string CharacterId;
        [SerializeField]
        private TMP_Text[] PlayerText;
        public EHCharacterData CachedCharacterData { get; private set; }

        #region monobehaviour methods

        protected void Awake()
        {
            Image_CharacterPortrait.color = new Color(.8f, .8f, .8f);
        }

        protected override void Start()
        {
            base.Start();
            if (!string.IsNullOrEmpty(CharacterId))
            {
                UpdateCharacterData(CharacterId);
            }
        }

        protected override void OnValidate()
        {
            base.OnValidate();
            if (!Application.isEditor)
            {
                return;
            }

            if (string.IsNullOrEmpty(CharacterId))
            {
                return;
            }
            this.name = char.ToUpper(CharacterId[0]) + CharacterId.Substring(1) + "Icon";
        }
        #endregion monobehaviour methods

        #region override methods
        public override void OnSelected()
        {
        }

        public override void OnDeselected()
        {
        }
        #endregion override methods

        public void UpdateCharacterData(string CharacterId)
        {
            if (EHGameInstance.Instance)
            {
                if (EHGameInstance.Instance.DataTableManager != null)
                {
                    CachedCharacterData = EHGameInstance.Instance.DataTableManager.GetCharacterDataById(CharacterId);
                    if (CachedCharacterData != null)
                    {
                        Image_CharacterPortrait.sprite = CachedCharacterData.CharacterIcon;
                        SetIsLocked(CachedCharacterData.IsLocked && !EHGameInstance.Instance.IsGameModeTypeSelected(EGameModeType.Training));
                    }

                }
            }
        }
        
        private void SetIsLocked(bool IsLocked)
        {
            LockIcon.gameObject.SetActive(IsLocked);
        }

        public void OnCharacterSelectPlayerIndex(int PlayerIndex)
        {
            PlayerText[PlayerIndex].gameObject.SetActive(true);
            Image_CharacterPortrait.color = new Color(1, 1, 1, 1);
            HighlightIcon.gameObject.SetActive(true);
        }

        public void OnCharacterDeselectPlayerIndex(int PlayerIndex)
        {
            PlayerText[PlayerIndex].gameObject.SetActive(false);
            foreach (var PText in PlayerText)
            {
                if (PText.gameObject.activeSelf) return;
            }
            Image_CharacterPortrait.color = new Color(.65f, .65f, .65f);
            HighlightIcon.gameObject.SetActive(false);
        }
    }
}