using EmptyHouseGames.ProjectHolo.DataTables;
using EmptyHouseGames.ProjectHolo.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EmptyHouseGames.ProjectHolo.UI.CharacterSelect
{
    public class EHCharacterPortrait : MonoBehaviour
    {
        #region const variables
        private readonly int Anim_OnSelect = Animator.StringToHash("OnSelect");
        private readonly int Anim_OnConfirmCharacter = Animator.StringToHash("OnConfirmCharacter");
        #endregion
        
        #region ui variables
        private Animator CharacterPortraitAnimator;
        [SerializeField]
        private Image CharacterPortaitImage;
        [SerializeField]
        private TMP_Text LockedText;
        #endregion
    
        private string CurrentCharacterId;
        
        private void Awake()
        {
            CharacterPortraitAnimator = GetComponent<Animator>();
            LockedText.gameObject.SetActive(false);
        }
    
        public void UpdateFromCharacterData(EHCharacterData CharacterData)
        {
            if (CurrentCharacterId == CharacterData.Id) return;
            
            CurrentCharacterId = CharacterData.Id;
            CharacterPortaitImage.sprite = CharacterData.CharacterSelectImage;
            LockedText.gameObject.SetActive(CharacterData.IsLocked && !EHGameInstance.Instance.IsGameModeTypeSelected(EGameModeType.Training));
            //CharacterPortraitAnimator.Play(Anim_OnSelect, -1, 0);
        }
    
        public void ConfirmCharacterSelection()
        {
            //CharacterPortraitAnimator.Play(Anim_OnConfirmCharacter);
        }
    
        public void CancelCharacterSelection()
        {
            CharacterPortraitAnimator.Rebind();
            if (gameObject.activeSelf)
            {
                CharacterPortraitAnimator.Update(0);
            }
        }
        
        public void SetPortraitOpacity(float Alpha)
        {
            CharacterPortaitImage.color = new Color(1, 1, 1, Alpha);
        }
    }
}

