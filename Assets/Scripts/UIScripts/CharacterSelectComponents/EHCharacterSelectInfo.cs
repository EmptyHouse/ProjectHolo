using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;


namespace EmptyHouseGames.ProjectHolo.UI
{
    public class EHCharacterSelectInfo : MonoBehaviour
    {
        private readonly int Anim_SelectChangeAnim = Animator.StringToHash("OnSelect");
        private readonly int Anim_ConfirmSelection = Animator.StringToHash("OnConfirmCharacter");
        private readonly int Anim_CancelSelection = Animator.StringToHash("Empty");

        [SerializeField]
        private TMP_Text CharacterName;
        [SerializeField]
        private Image CharacterPortrait;
        private EHCharacterPreview PreviewCharacter;
        [FormerlySerializedAs("CharacterSelectAnim")] [SerializeField]
        private Animator CharacterPortraitAnim;
        [SerializeField] 
        private EHCharacterColorSelect CharacterColorSelect;
        private bool IsActive = true;

        public void UpdateFromCharacterData(EHCharacterData CharacterData)
        {
            SetPreviewActive(CharacterData != null);
            if (CharacterData == null)
            {
                return;
            }
            CharacterName.text = CharacterData.CharacterName;
            CharacterPortrait.sprite = CharacterData.CharacterSelectImage;
            CharacterPortraitAnim?.Play(Anim_SelectChangeAnim, -1, 0);
            PreviewCharacter?.UpdateCharacterPreview(CharacterData.Id);
        }

        private void SetPreviewActive(bool IsActive)
        {
            if (this.IsActive == IsActive)
            {
                return;
            }

            this.IsActive = IsActive;
            PreviewCharacter.gameObject.SetActive(IsActive);
            gameObject.SetActive(IsActive);
            CharacterPortrait.gameObject.SetActive(IsActive);
            CharacterName.gameObject.SetActive(IsActive);
        }
        
        public void UpdateCharacterColorSelection(int ColorSelection)
        {
            CharacterColorSelect.UpdateColorSelection(ColorSelection);
            PreviewCharacter.SetCharacterColorPalette(ColorSelection);
        }

        private void OnCharacterSelectionConfirmed()
        {
            CharacterPortraitAnim?.Play(Anim_ConfirmSelection);
        }

        public void OnCharacterSelectionCancelled()
        {
            CharacterPortraitAnim?.Play(Anim_CancelSelection);
        }

        public void SetPreviewCharacter(EHCharacterPreview PreviewCharacter)
        {
            this.PreviewCharacter = PreviewCharacter;
        }

        public void UpdatePlayerSelectionState(EHCharacterSelectScene.EPlayerSelectionState PlayerSelectionState)
        {
            CharacterColorSelect.gameObject.SetActive(PlayerSelectionState == EHCharacterSelectScene.EPlayerSelectionState.ColorSelection);
            
            switch (PlayerSelectionState)
            {
                case EHCharacterSelectScene.EPlayerSelectionState.Confirmed:
                    OnCharacterSelectionConfirmed();
                    break;
                case EHCharacterSelectScene.EPlayerSelectionState.ColorSelection:
                    OnCharacterSelectionCancelled();
                    break;
            }
        }
    }
}