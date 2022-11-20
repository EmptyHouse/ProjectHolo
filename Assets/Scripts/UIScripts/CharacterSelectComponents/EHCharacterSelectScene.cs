using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EmptyHouseGames.ProjectHolo.UI
{
    public class EHCharacterSelectScene : EHBaseScene
    {
        private struct FCharacterSelectState
        {
            public int CharacterIndex;
            public bool IsConfirmed;
        }
        [SerializeField] 
        private List<EHUIController> PlayerControllers;
        private FCharacterSelectState[] CurrentCharacterSelection = new FCharacterSelectState[2];
        private float EndTime;
        [SerializeField] 
        private TMP_Text TimeRemainingText;
        
        [SerializeField]
        private List<EHCharacterSelectInfo> CharacterInfoList = new List<EHCharacterSelectInfo>();

        #region monobehaviour methods
        protected override void Awake()
        {
            base.Awake();
            InitializeControllers();
        }

        private void Update()
        {
            EndTime -= Time.deltaTime;
            TimeRemainingText.text = EndTime.ToString("00");
            if (EndTime <= 0)
            {
                EHDebugUI.Instance.PrintMessage("Time Has Ended");
            }
        }
        #endregion monobehaviour methods

        #region override methods

        private void InitializeControllers()
        {
            for (int i = 0; i < PlayerControllers.Count; ++i)
            {
                EHUIController Controller = PlayerControllers[i];
                Controller.Index = i;
                Controller.OnDirectionalEvent += OnJoystickEvent;
            }
        }
        
        protected void SelectCharacterIndex(int SelectableIndex, int PlayerIndex)
        {
            EHCharacterIcon PreviousIcon = (EHCharacterIcon) SelectableUIList[CurrentCharacterSelection[PlayerIndex].CharacterIndex];
            SelectableIndex = EHMath.Mod(SelectableIndex, SelectableUIList.Count);
            CurrentCharacterSelection[PlayerIndex].CharacterIndex = SelectableIndex;
            EHCharacterIcon CurrentIcon = (EHCharacterIcon)SelectableUIList[SelectableIndex];
            string CharacterId = CurrentIcon.CharacterId; ;
            if (!string.IsNullOrEmpty(CharacterId))
            {
                EHCharacterData CharacterData = EHGameInstance.Instance.DataTableManager.GetCharacterDataById(CharacterId);
                CharacterInfoList[PlayerIndex].UpdateFromCharacterData(CharacterData);
            }
        }

        protected void ConfirmCharacterSelect(int PlayerIndex)
        {
            int PlayerSelection = CurrentCharacterSelection[PlayerIndex].CharacterIndex;

            string CharacterId = ((EHCharacterIcon) SelectableUIList[PlayerSelection]).CharacterId;
            if (!string.IsNullOrEmpty((CharacterId)))
            {
                //CharacterInfoList[PlayerIndex].
            }
        }

        protected void CancelCharacterSelect(int PlayerIndex)
        {
            
        }

        private void OnJoystickEvent(FVector2Int ControllerInput, int PlayerIndex)
        {
            if (ControllerInput.Y == 0) return;
            int NewIndex = CurrentCharacterSelection[PlayerIndex].CharacterIndex + ControllerInput.Y;
            SelectCharacterIndex(NewIndex, PlayerIndex);
        }

        private void OnButtonEvent(EHUIController.EUIButtonInput ButtonInput, int PlayerIndex)
        {
            switch (ButtonInput)
            {
                case EHUIController.EUIButtonInput.Submit:
                    ConfirmCharacterSelect(PlayerIndex);
                    return;
                case EHUIController.EUIButtonInput.Cancel:
                    CancelCharacterSelect(PlayerIndex);
                    return;
            }
        }

        public override void ShowScene()
        {
            base.ShowScene();
            EndTime = Time.time + 60;
        }
        #endregion override methods
    }
}