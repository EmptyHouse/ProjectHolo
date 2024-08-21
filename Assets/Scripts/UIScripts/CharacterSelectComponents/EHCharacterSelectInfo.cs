using System;
using System.Collections;
using System.Collections.Generic;
using JetBrains.Annotations;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;


namespace EmptyHouseGames.ProjectHolo.UI
{
    public class EHCharacterSelectInfo : MonoBehaviour
    {
        [SerializeField] 
        private EHLocalizedTextComponent CharacterName;
        [SerializeField] private TMP_Text ReadyText;
        private EHCharacterPreview PreviewCharacter;
        [SerializeField] 
        private EHCharacterPortrait CharacterPortraitGroup;
        [SerializeField] 
        private EHCharacterColorSelect CharacterColorSelect;
        [SerializeField] 
        private EHUIControllerBindingScreen PlayerRebindScreen;
        [SerializeField]
        private RectTransform RebindContextAction;
        private bool IsActive = true;
        private EHCharacterData CachedCharacterData;
        private int CachedColorPalette;

        public void UpdateFromCharacterData(EHCharacterData CharacterData)
        {
            CachedCharacterData = CharacterData;
            SetPreviewActive(CharacterData != null);
            if (CharacterData == null)
            {
                return;
            }
            CharacterName.SetText(CharacterData.CharacterName);
            CharacterPortraitGroup.UpdateFromCharacterData(CharacterData);
            //PreviewCharacter?.UpdateCharacterPreview(CharacterData.Id);
        }

        private void SetPreviewActive(bool IsActive)
        {
            if (this.IsActive == IsActive)
            {
                return;
            }
            
            if (!IsActive)
            {
                CharacterPortraitGroup.CancelCharacterSelection();
            }

            this.IsActive = IsActive;
            CharacterPortraitGroup.gameObject.SetActive(IsActive);
            if (!IsActive)
            {
                PreviewCharacter.gameObject.SetActive(false);
                ReadyText.gameObject.SetActive(false);
            }
            gameObject.SetActive(IsActive);
            CharacterName.gameObject.SetActive(IsActive);
        }
        
        public void UpdateCharacterColorSelection(int ColorSelection)
        {
            CharacterColorSelect.UpdateColorSelection(ColorSelection);
            PreviewCharacter.SetCharacterColorPalette(ColorSelection);
            CachedColorPalette = ColorSelection;
        }

        private void OnCharacterSelectionConfirmed()
        {
            CharacterPortraitGroup.ConfirmCharacterSelection();
        }

        public void OnCharacterSelectionCancelled()
        {
            CharacterPortraitGroup.CancelCharacterSelection();
        }

        public void SetPreviewCharacter(EHCharacterPreview PreviewCharacter)
        {
            this.PreviewCharacter = PreviewCharacter;
        }

        public void UpdatePlayerSelectionState(int PlayerIndex, EHCharacterSelectScene.EPlayerSelectionState PlayerSelectionState)
        {
            CharacterColorSelect.gameObject.SetActive(PlayerSelectionState == EHCharacterSelectScene.EPlayerSelectionState.ColorSelection);
            bool IsPlayerInput = EHGameInstance.Instance.GetPlayerInputDeviceByIndex(PlayerIndex) != null;
            switch (PlayerSelectionState)
            {
                case EHCharacterSelectScene.EPlayerSelectionState.Confirmed:
                    OnCharacterSelectionConfirmed(); 
                    CharacterPortraitGroup.gameObject.SetActive(true);
                    CharacterPortraitGroup.SetPortraitOpacity(.5f);
                    PreviewCharacter.gameObject.SetActive(true);
                    ReadyText.gameObject.SetActive(true);
                    RebindContextAction.gameObject.SetActive(false);
                    break;
                case EHCharacterSelectScene.EPlayerSelectionState.ColorSelection:
                    CharacterPortraitGroup.gameObject.SetActive(true);
                    CharacterPortraitGroup.SetPortraitOpacity(.5f);
                    PreviewCharacter.gameObject.SetActive(true);
                    PreviewCharacter.UpdateCharacterPreview(CachedCharacterData.Id);
                    PreviewCharacter.PlayVoiceLine();
                    UpdateCharacterColorSelection(CachedColorPalette);
                    ReadyText.gameObject.SetActive(false);
                    RebindContextAction.gameObject.SetActive(false);
                    break;
                case EHCharacterSelectScene.EPlayerSelectionState.NotSelected:
                    CharacterPortraitGroup.SetPortraitOpacity(1.0f);
                    CharacterPortraitGroup.gameObject.SetActive(IsActive);
                    PreviewCharacter.gameObject.SetActive(false);
                    OnCharacterSelectionCancelled();
                    ReadyText.gameObject.SetActive(false);
                    RebindContextAction.gameObject.SetActive(IsPlayerInput);
                    break;
            }
        }

        public EHUIControllerBindingScreen GetControllerRebindScreen()
        {
            return PlayerRebindScreen;
        }

        public void OpenPlayerRebindScreen(EHUIController Controller)
        {
            PlayerRebindScreen.OpenControllerRebindingScreen(Controller);
        }
    }
}