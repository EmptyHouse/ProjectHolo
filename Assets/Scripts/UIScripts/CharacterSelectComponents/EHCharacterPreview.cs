using System;
using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.UI
{
    public class EHCharacterPreview : MonoBehaviour
    {
        private const string IdleTag = "_Idle";
        private const string SelectedTag = "_Selected";
        private const string CharacterSelectScreenId = "SelectionScreen";
        
        private Animator PreviewAnimator;
        private EHCharacterPalette CharacterPalette;
        public int PlayerIndex => playerIndex;
        [SerializeField]
        private int playerIndex = 0;
        [SerializeField]
        private string DefaultId;
        
        private string CurrentCharacterId;

        #region monobehaviour methods
        private void Awake()
        {
            PreviewAnimator = GetComponent<Animator>();
            CharacterPalette = GetComponent<EHCharacterPalette>();
        }

        private void Start()
        {
            UpdateCharacterPreview(DefaultId);
        }

        #endregion monobehaivour methods

        public void UpdateCharacterPreview(string CharacterId)
        {
            EHCharacterData CharacterData = EHGameInstance.Instance.DataTableManager.GetCharacterDataById(CharacterId);
            if (CharacterData == null)
            {
                Debug.LogWarning("Invalid Character Id: " + CharacterId);
                return;
            }
            
            CurrentCharacterId = CharacterId;
            PreviewAnimator.Play(CharacterId + IdleTag);
        }

        public void UpdateCharacterWasSelected(bool WasSelected)
        {
            PreviewAnimator.Play(CurrentCharacterId + (WasSelected ? SelectedTag : IdleTag));
        }

        public void SetCharacterColorPalette(int Index)
        {
            EHCharacterData CharacterData =
                EHGameInstance.Instance.DataTableManager.GetCharacterDataById(CurrentCharacterId);
            if (CharacterData == null)
            {
                // Debug.LogWarning("Invalid CharacterId: " + CurrentCharacterId);
                return;
            }
            
            CharacterPalette.AssignColorPalette(CharacterData.Id, Index);
        }
    }
}