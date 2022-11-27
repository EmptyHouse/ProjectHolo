using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using Random = System.Random;

namespace EmptyHouseGames.ProjectHolo.UI
{
    public class EHCharacterSelectScene : EHBaseScene
    {
        private enum ECharacterSelectState
        {
            Selecting,
            Ready,
        }
        
        private struct FCharacterSelectState
        {
            public int CharacterIndex;
            public bool IsConfirmed;
        }

        [SerializeField] 
        private SceneField LevelToLoad;
        [SerializeField]
        private string BackgroundSceneId;
        
        [SerializeField] 
        private List<EHUIController> PlayerControllers;
        private FCharacterSelectState[] CurrentCharacterSelection = new FCharacterSelectState[2];
        private float EndTime;
        [SerializeField] 
        private TMP_Text TimeRemainingText;
        
        [SerializeField]
        private List<EHCharacterSelectInfo> CharacterInfoList = new List<EHCharacterSelectInfo>();

        [SerializeField]
        private FadeInUI FadeInUI;

        private ECharacterSelectState CurrentState;
        #region monobehaviour methods
        protected override void Awake()
        {
            base.Awake();
            SetCharacterSelectionState(ECharacterSelectState.Selecting);
            FadeInUI.FadeOut(1);
        }

        protected void Start()
        {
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
                Controller.OnButtonPressedEvent += OnButtonEvent;
                SelectCharacterIndex(0, i);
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
                PreviousIcon.OnCharacterDeselectPlayerIndex(PlayerIndex);
                CurrentIcon.OnCharacterSelectPlayerIndex(PlayerIndex);
            }
        }

        protected void ConfirmCharacterSelect(int PlayerIndex)
        {
            int PlayerSelection = CurrentCharacterSelection[PlayerIndex].CharacterIndex;
            FCharacterSelectState SelectionState = CurrentCharacterSelection[PlayerIndex];
            EHCharacterIcon CurrentCharacterIcon = (EHCharacterIcon) SelectableUIList[PlayerSelection];
            string CharacterId = CurrentCharacterIcon.CharacterId;
            if (!string.IsNullOrEmpty((CharacterId)))
            {
                if (SelectionState.IsConfirmed)
                {
                    return;
                }

                CurrentCharacterSelection[PlayerIndex].IsConfirmed = true;
                CharacterInfoList[PlayerIndex].OnCharacterSelectionConfirmed();
                CurrentCharacterIcon.OnCharacterDeselectPlayerIndex(PlayerIndex);
            }
            
            // Check if all characters are ready
            foreach (FCharacterSelectState SelectState in CurrentCharacterSelection)
            {
                if (!SelectState.IsConfirmed) return;
            }

            SetCharacterSelectionState(ECharacterSelectState.Ready);
        }

        protected void CancelCharacterSelect(int PlayerIndex)
        {
            int PlayerSelection = CurrentCharacterSelection[PlayerIndex].CharacterIndex;
            FCharacterSelectState SelectionState = CurrentCharacterSelection[PlayerIndex];
            EHCharacterIcon CharacterIcon = (EHCharacterIcon) SelectableUIList[PlayerSelection];
            string CharacterId = CharacterIcon.CharacterId;
            if (!SelectionState.IsConfirmed)
            {
                // we may want to set it up so that we back out of the character select at this point
                return;
            }

            CurrentCharacterSelection[PlayerIndex].IsConfirmed = false;
            CharacterInfoList[PlayerIndex].OnCharacterSelectionCancelled();;
            CharacterIcon.OnCharacterSelectPlayerIndex(PlayerIndex);
        }

        private void OnJoystickEvent(FVector2Int ControllerInput, int PlayerIndex)
        {
            if (CurrentCharacterSelection[PlayerIndex].IsConfirmed) return;
            
            if (ControllerInput.Y == 0) return;
            int NewIndex = CurrentCharacterSelection[PlayerIndex].CharacterIndex - ControllerInput.Y;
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
            EndTime = 60;
        }
        #endregion override methods

        private void SetCharacterSelectionState(ECharacterSelectState State)
        {
            if (CurrentState == State) return;
            CurrentState = State;
            switch (State)
            {
                case ECharacterSelectState.Selecting:

                    break;
                case ECharacterSelectState.Ready:
                    StartCoroutine(TransitionFromSelectToGameCoroutine());
                    break; 
            }
        }

        private IEnumerator TransitionFromSelectToGameCoroutine()
        {
            yield return new WaitForSeconds(.6f);
            float TimeToFadeIn = 1;
            FadeInUI.FadeIn(TimeToFadeIn);
            yield return new WaitForSeconds(TimeToFadeIn);
            List<FPlayerMatchConfig> PlayerCharacterConfigs = new List<FPlayerMatchConfig>();
            foreach (FCharacterSelectState Selection in CurrentCharacterSelection)
            {
                EHCharacterIcon SelectedIcon = (EHCharacterIcon)SelectableUIList[Selection.CharacterIndex];
                PlayerCharacterConfigs.Add(new FPlayerMatchConfig()
                {
                    CharacterId = SelectedIcon.CharacterId,
                    
                });
            }

            EHMatchConfig PreviousMatchConfig = EHGameInstance.Instance.GameConfig;
            PreviousMatchConfig.PlayerConfigs[0].CharacterId = PlayerCharacterConfigs[0].CharacterId;
            PreviousMatchConfig.PlayerConfigs[1].CharacterId = PlayerCharacterConfigs[1].CharacterId;
            
            // Load in map here
            EHGameInstance.Instance.SetGameConfig(PreviousMatchConfig);
            EHWorldDataRow BackgroundData = EHGameInstance.Instance.DataTableManager.GetWorldDataById(BackgroundSceneId);
            EHGameInstance.Instance.LoadLevel(LevelToLoad, BackgroundData.SceneToLoad);
        }
    }
}