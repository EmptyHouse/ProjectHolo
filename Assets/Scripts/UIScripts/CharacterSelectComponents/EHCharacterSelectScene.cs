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
        private enum ECharacterSelectState
        {
            Selecting,
            Ready,
        }

        public enum EPlayerSelectionState
        {
            NotSelected,
            ColorSelection,
            Confirmed,
        }
        
        private struct FCharacterSelectState
        {
            public int CharacterIndex;
            public byte ColorIndex;
            public EPlayerSelectionState PlayerSelectionState;
            public FVector2Int PreviousControllerInput;
        }
        
        [SerializeField]
        private float CountDownTime = 60;
        [Header("UI Elements")]
        [SerializeField] 
        private SceneField LevelToLoad;
        [SerializeField] 
        private SceneField OnBackLevelToLoad;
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
        private int PlayerCount = 0;
        private InputDevice PrimaryPlayerInput;
        private int SelectedCount = 0;
        
        #region monobehaviour methods
        protected override void Awake()
        {
            base.Awake();
            SetCharacterSelectionState(ECharacterSelectState.Selecting);
            FadeInUI.FadeOut(1);
        }

        protected void Start()
        {
            foreach (EHCharacterPreview Preview in GameObject.FindObjectsOfType<EHCharacterPreview>())
            {
                if (Preview.PlayerIndex < 0 || Preview.PlayerIndex >= CharacterInfoList.Count)
                {
                    continue;
                }

                CharacterInfoList[Preview.PlayerIndex].SetPreviewCharacter(Preview);
            }
            
            InitializeControllers();
        }

        private void Update()
        {
            EndTime -= Time.deltaTime;
            TimeRemainingText.text = EndTime.ToString("00");
            if (EndTime <= 0)
            {
                SetCharacterSelectionState(ECharacterSelectState.Ready);
            }
        }

        private void OnDestroy()
        {
            for (int i = 0; i < PlayerControllers.Count; ++i)
            {
                EHUIController Controller = PlayerControllers[i];
                Controller.Index = i;
                Controller.OnDirectionalEvent -= OnJoystickEvent;
                Controller.OnButtonPressedEvent -= OnButtonEvent;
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
                SelectCharacterIndex(-1, i, false);
                CurrentCharacterSelection[i].PreviousControllerInput = FVector2Int.Zero;
            }

            PlayerCount = 1;
            if (EHGameInstance.Instance.Player1InputDevice != null &&
                EHGameInstance.Instance.Player2InputDevice != null)
            {
                PlayerControllers[0].InitializePlayerInput(EHGameInstance.Instance.Player1InputDevice);
                PlayerControllers[1].InitializePlayerInput(EHGameInstance.Instance.Player2InputDevice);
                PlayerCount = 2;
                SelectCharacterIndex(0, 0);
                SelectCharacterIndex(0, 1);
            }
            else if (EHGameInstance.Instance.Player1InputDevice != null)
            {
                PrimaryPlayerInput = EHGameInstance.Instance.Player1InputDevice;
                PlayerControllers[0].InitializePlayerInput(PrimaryPlayerInput);
                SelectCharacterIndex(0, 0);
            }
            else if (EHGameInstance.Instance.Player2InputDevice != null)
            {
                PrimaryPlayerInput = EHGameInstance.Instance.Player2InputDevice;
                PlayerControllers[1].InitializePlayerInput(PrimaryPlayerInput);
                SelectCharacterIndex(0, 1);
            }
            else
            {
                PrimaryPlayerInput = null;
                PlayerControllers[0].InitializePlayerInput(PrimaryPlayerInput);
            }
        }

        protected void SelectCharacterIndex(int CharacterIndex, int PlayerIndex, bool AllowRollover = true)
        {
            int PreviousSelectionIndex = CurrentCharacterSelection[PlayerIndex].CharacterIndex;
            if (PreviousSelectionIndex >= 0 && PreviousSelectionIndex < CurrentCharacterSelection.Length)
            {
                EHCharacterIcon PreviousIcon = (EHCharacterIcon) SelectableUIList[PreviousSelectionIndex];
                PreviousIcon.OnCharacterDeselectPlayerIndex(PlayerIndex);
            }
            
            if (AllowRollover)
                CharacterIndex = EHMath.Mod(CharacterIndex, SelectableUIList.Count);
            
            string CharacterId = null;
            EHCharacterIcon CurrentIcon = null;
            CurrentCharacterSelection[PlayerIndex].CharacterIndex = CharacterIndex;
            if (CharacterIndex >= 0 && CharacterIndex < CurrentCharacterSelection.Length)
            {
                CurrentIcon = (EHCharacterIcon)SelectableUIList[CharacterIndex];
                CharacterId = CurrentIcon.CharacterId;
            }
            
            EHCharacterData CharacterData = EHGameInstance.Instance.DataTableManager.GetCharacterDataById(CharacterId);
            CharacterInfoList[PlayerIndex].UpdateFromCharacterData(CharacterData);
            CurrentIcon?.OnCharacterSelectPlayerIndex(PlayerIndex);
            byte ColorIndex = GetNextAvailableColorSelectionIndex(PlayerIndex, 0);
            SetColorSelection(PlayerIndex, ColorIndex);
        }

        protected void ConfirmCharacterSelect(int PlayerIndex)
        {
            int PlayerSelection = CurrentCharacterSelection[PlayerIndex].CharacterIndex;
            FCharacterSelectState SelectionState = CurrentCharacterSelection[PlayerIndex];
            EHCharacterIcon CurrentCharacterIcon = (EHCharacterIcon) SelectableUIList[PlayerSelection];
            string CharacterId = CurrentCharacterIcon.CharacterId;
            if (!string.IsNullOrEmpty((CharacterId)))
            {
                if (SelectionState.PlayerSelectionState == EPlayerSelectionState.Confirmed)
                {
                    return;
                }

                switch (SelectionState.PlayerSelectionState)
                {
                    case EPlayerSelectionState.NotSelected:
                        SetPlayerSelectionState(PlayerIndex, EPlayerSelectionState.ColorSelection);
                        CurrentCharacterIcon.OnCharacterDeselectPlayerIndex(PlayerIndex);
                        break;
                    case EPlayerSelectionState.ColorSelection:
                        SetPlayerSelectionState(PlayerIndex, EPlayerSelectionState.Confirmed);
                        // Check if all characters are ready
                        if (SelectedCount >= 2)
                        {
                            SetCharacterSelectionState(ECharacterSelectState.Ready);
                        }
                        else
                        {
                            foreach (FCharacterSelectState SelectState in CurrentCharacterSelection)
                            {
                                if (SelectionState.PlayerSelectionState != EPlayerSelectionState.Confirmed)
                                {
                                    if (PlayerCount == 1)
                                    {
                                        PlayerControllers[PlayerIndex].UnregisterPlayerInput();
                                        int NewPlayerIndex = (PlayerIndex + 1) % PlayerControllers.Count;
                                        SelectCharacterIndex(0, NewPlayerIndex);
                                        PlayerControllers[NewPlayerIndex].InitializePlayerInput(PrimaryPlayerInput);
                                    }
                                }
                            }
                        }
                        break;
                    case EPlayerSelectionState.Confirmed:
                        break;
                }
            }
        }

        private string GetCharacterIdBySelectionIndex(int CharacterIndex)
        {
            if (CharacterIndex < 0 || CharacterIndex >= SelectableUIList.Count) return null;
            
            EHCharacterIcon Icon = (EHCharacterIcon) SelectableUIList[CharacterIndex];
            return Icon.CharacterId;
        }

        protected void CancelCharacterSelect(int PlayerIndex)
        {
            int PlayerSelection = CurrentCharacterSelection[PlayerIndex].CharacterIndex;
            FCharacterSelectState SelectionState = CurrentCharacterSelection[PlayerIndex];
            EHCharacterIcon CharacterIcon = (EHCharacterIcon) SelectableUIList[PlayerSelection];
            switch (SelectionState.PlayerSelectionState)
            {
                case EPlayerSelectionState.NotSelected:
                    if (PlayerCount > 1 || SelectedCount <= 0)
                    {
                        EHGameInstance.Instance.LoadLevel(OnBackLevelToLoad);
                        // we may want to set it up so that we back out of the character select at this point
                    }
                    else if (PlayerCount == 1)
                    {
                        int NewPlayerIndex = (PlayerIndex + 1) % PlayerControllers.Count;
                        PlayerControllers[PlayerIndex].UnregisterPlayerInput();
                        PlayerControllers[NewPlayerIndex].InitializePlayerInput(PrimaryPlayerInput);
                        if (SelectedCount <= 0)
                        {
                            EHGameInstance.Instance.LoadLevel(OnBackLevelToLoad);
                        }
                        SelectCharacterIndex(-1, PlayerIndex, false);
                        SelectCharacterIndex(0, NewPlayerIndex);
                        SetPlayerSelectionState(PlayerIndex, EPlayerSelectionState.NotSelected);
                        SetPlayerSelectionState(NewPlayerIndex, EPlayerSelectionState.NotSelected);
                    }
                    break;
                case EPlayerSelectionState.ColorSelection:
                    SetPlayerSelectionState(PlayerIndex, EPlayerSelectionState.NotSelected);
                    SelectCharacterIndex(SelectionState.CharacterIndex, PlayerIndex);
                    break;
                case EPlayerSelectionState.Confirmed:
                    CharacterInfoList[PlayerIndex].OnCharacterSelectionCancelled();;
                    CharacterIcon.OnCharacterSelectPlayerIndex(PlayerIndex);
                    SetPlayerSelectionState(PlayerIndex, EPlayerSelectionState.ColorSelection);
                    break;
            }

            
        }

        private void SetPlayerSelectionState(int PlayerIndex, EPlayerSelectionState PlayerSelectionState)
        {
            FCharacterSelectState SelectionState = CurrentCharacterSelection[PlayerIndex];
            if (SelectionState.PlayerSelectionState == PlayerSelectionState)
            {
                return;
            }

            SelectionState.PlayerSelectionState = PlayerSelectionState;
            CurrentCharacterSelection[PlayerIndex] = SelectionState;
            CharacterInfoList[PlayerIndex].UpdatePlayerSelectionState(PlayerSelectionState);
            // Update the total selected count
            SelectedCount = 0; 
            for (int i = 0; i < CurrentCharacterSelection.Length; ++i)
            {
                if (CurrentCharacterSelection[i].PlayerSelectionState == EPlayerSelectionState.Confirmed)
                    ++SelectedCount;
            }
        }

        private EPlayerSelectionState GetPlayerSelectionState(int PlayerIndex)
        {
            FCharacterSelectState SelectionState = CurrentCharacterSelection[PlayerIndex];
            return SelectionState.PlayerSelectionState;
        }

        private void OnJoystickEvent(FVector2Int ControllerInput, int PlayerIndex)
        {
            EPlayerSelectionState PlayerSelectionState = GetPlayerSelectionState(PlayerIndex);
            FVector2Int PreviousInput = CurrentCharacterSelection[PlayerIndex].PreviousControllerInput;
            CurrentCharacterSelection[PlayerIndex].PreviousControllerInput = ControllerInput;
            if (PlayerSelectionState == EPlayerSelectionState.Confirmed) return;
            switch (PlayerSelectionState)
            {
                case EPlayerSelectionState.NotSelected:
                    if (ControllerInput.Y == 0 || ControllerInput.Y == PreviousInput.Y) return;
                    int NewIndex = CurrentCharacterSelection[PlayerIndex].CharacterIndex - ControllerInput.Y;
                    CurrentCharacterSelection[PlayerIndex].ColorIndex = 0;
                    SelectCharacterIndex(NewIndex, PlayerIndex);
                    break;
                case EPlayerSelectionState.ColorSelection:
                    if (ControllerInput.X == 0 || ControllerInput.X == PreviousInput.X) return;
                    byte UpdateColorIndex = GetNextAvailableColorSelectionIndex(PlayerIndex, ControllerInput.X);
                    SetColorSelection(PlayerIndex, UpdateColorIndex);
                    break;
            }
        }
        
        private byte GetNextAvailableColorSelectionIndex(int PlayerIndex, int InputOffset)
        {
            FCharacterSelectState SelectionState = CurrentCharacterSelection[PlayerIndex];
            FCharacterSelectState OpponentSelectState = CurrentCharacterSelection[GetOpponentPlayerIndex(PlayerIndex)];
            EHCharacterData CharacterData =
                EHGameInstance.Instance.DataTableManager.GetCharacterDataById(
                    GetCharacterIdBySelectionIndex(SelectionState.CharacterIndex));
            if (CharacterData == null) return 0;

            int UpdatedIndex = EHMath.Mod(SelectionState.ColorIndex + InputOffset, CharacterData.ColorPalettes.Count);
            InputOffset = InputOffset >= 0 ? 1 : -1;
            if (OpponentSelectState.CharacterIndex == SelectionState.CharacterIndex && 
                OpponentSelectState.ColorIndex == UpdatedIndex)
            {
                UpdatedIndex = EHMath.Mod(UpdatedIndex + InputOffset, CharacterData.ColorPalettes.Count);
            }
            return (byte)UpdatedIndex;
        }

        private void SetColorSelection(int PlayerIndex, byte ColorIndex)
        {
            FCharacterSelectState CharacterSelectState = CurrentCharacterSelection[PlayerIndex];
            CharacterSelectState.ColorIndex = ColorIndex;
            CurrentCharacterSelection[PlayerIndex] = CharacterSelectState;
            CharacterInfoList[PlayerIndex].UpdateCharacterColorSelection(ColorIndex);
        }

        private int GetOpponentPlayerIndex(int PlayerIndex) => EHMath.Mod(PlayerIndex + 1, 2);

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

        public override void OnShowScene()
        {
            base.OnShowScene();
            EndTime = CountDownTime;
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
            byte playerId = 0;
            EHMatchConfig PreviousMatchConfig = EHGameInstance.Instance.GameConfig;
            foreach (FCharacterSelectState Selection in CurrentCharacterSelection)
            {
                EHCharacterIcon SelectedIcon = (EHCharacterIcon)SelectableUIList[Selection.CharacterIndex];
                FPlayerMatchConfig MatchConfig = PreviousMatchConfig.PlayerConfigs[playerId++];
                MatchConfig.CharacterId = SelectedIcon.CharacterId;
                MatchConfig.ColorPalette = Selection.ColorIndex;
                PlayerCharacterConfigs.Add(MatchConfig);
            }
            
            PreviousMatchConfig.PlayerConfigs[0] = PlayerCharacterConfigs[0];
            PreviousMatchConfig.PlayerConfigs[1] = PlayerCharacterConfigs[1];
            
            // Load in map here
            EHGameInstance.Instance.SetGameConfig(PreviousMatchConfig);
            EHWorldDataRow BackgroundData = EHGameInstance.Instance.DataTableManager.GetWorldDataById(BackgroundSceneId);
            EHGameInstance.Instance.LoadLevel(LevelToLoad, BackgroundData.SceneToLoad);
        }

        public override void OnBackButtonPressed()
        {
            EHGameInstance.Instance.LoadLevel(OnBackLevelToLoad);
        }
    }
}