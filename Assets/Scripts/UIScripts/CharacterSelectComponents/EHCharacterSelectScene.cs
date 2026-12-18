using System.Collections;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo.DataTables;
using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.UI.HUD;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EmptyHouseGames.ProjectHolo.UI.CharacterSelect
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
            ControllerRebinding,
        }
        
        private struct FCharacterSelectState
        {
            public int CharacterIndex;
            public byte ColorIndex;
            public EPlayerSelectionState PlayerSelectionState;
            public FVector2Int PreviousControllerInput;
        }
        
        [Header("UI Elements")]
        [SerializeField]
        private Canvas CharacterInfoCanvas;
        [SerializeField] 
        private SceneField OnBackLevelToLoad;
        [SerializeField]
        private TMP_Text TitleText;

        [SerializeField] 
        private List<EHUIController> PlayerControllers;
        private FCharacterSelectState[] CurrentCharacterSelection = new FCharacterSelectState[2];
        [SerializeField] 
        private TMP_Text TimeRemainingText;
        
        [SerializeField]
        private List<EHCharacterSelectInfo> CharacterInfoList = new List<EHCharacterSelectInfo>();

        [SerializeField]
        private EHFadeInUI FadeInUI;
        private ECharacterSelectState CurrentState;
        private int PlayerCount = 0;
        private InputDevice PrimaryPlayerInput;
        private int SelectedCount = 0;
        private int SinglePlayerIndex = 0;
        // Set by OpenStageSelectNext, for the next time this scene is shown
        private static bool ShouldOpenStageSelect;
        
        #region monobehaviour methods
        protected override void Awake()
        {
            base.Awake();
            SetCharacterSelectionState(ECharacterSelectState.Selecting);
            FadeInUI.FadeOut(1);
            
            foreach (EHCharacterPreview Preview in GameObject.FindObjectsOfType<EHCharacterPreview>())
            {
                if (Preview.PlayerIndex < 0 || Preview.PlayerIndex >= CharacterInfoList.Count)
                {
                    continue;
                }
                CharacterInfoList[Preview.PlayerIndex].SetPreviewCharacter(Preview);
            }
        }

        protected override void Start()
        {
            base.Start();
            GetComponentInParent<Canvas>().worldCamera = UnityEngine.Camera.main;
            CharacterInfoCanvas.transform.SetParent(null);
            CharacterInfoCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler Scaler = CharacterInfoCanvas.GetComponent<CanvasScaler>();
            Scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            Scaler.referenceResolution = new Vector2(1920, 1080);
        }

        private void OnDestroy()
        {
            for (int i = 0; i < PlayerControllers.Count; ++i)
            {
                EHUIController Controller = PlayerControllers[i];
                Controller.Index = i;
                Controller.UninitializePlayerInput();
            }
        }

        #endregion monobehaviour methods

        /// <summary>
        /// The next time character select loads, it goes straight to stage select and keeps the characters of the last match
        /// </summary>
        public static void OpenStageSelectNext() => ShouldOpenStageSelect = true;

        #region override methods
        private void InitializeControllers()
        {
            // Detach devices from HUD to allow us to use them per player
            AssociatedHUD.UninitializeAllPlayerDevices();
            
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
                PlayerControllers[0].InitializePlayerInput(new InputDevice[] {EHGameInstance.Instance.Player1InputDevice});
                PlayerControllers[1].InitializePlayerInput(new InputDevice[] {EHGameInstance.Instance.Player2InputDevice});
                PlayerCount = 2;
                SelectCharacterIndex(0, 0);
                SelectCharacterIndex(0, 1);
            }
            else if (EHGameInstance.Instance.Player1InputDevice != null)
            {
                PrimaryPlayerInput = EHGameInstance.Instance.Player1InputDevice;
                PlayerControllers[0].InitializePlayerInput(new InputDevice[] {PrimaryPlayerInput});
                SelectCharacterIndex(0, 0);
                SinglePlayerIndex = 0;
            }
            else if (EHGameInstance.Instance.Player2InputDevice != null)
            {
                PrimaryPlayerInput = EHGameInstance.Instance.Player2InputDevice;
                PlayerControllers[1].InitializePlayerInput(new InputDevice[]{PrimaryPlayerInput});
                SelectCharacterIndex(0, 1);
                SinglePlayerIndex = 1;
            }
            else
            {
                PrimaryPlayerInput = null;
                PlayerControllers[0].InitializePlayerInput(new InputDevice[]{PrimaryPlayerInput});
            }
        }

        protected void SelectCharacterIndex(int CharacterIndex, int PlayerIndex, bool AllowRollover = true)
        {
            int PreviousSelectionIndex = CurrentCharacterSelection[PlayerIndex].CharacterIndex;
            if (PreviousSelectionIndex >= 0 && PreviousSelectionIndex < SelectableUIList.Count)
            {
                EHCharacterIcon PreviousIcon = (EHCharacterIcon) SelectableUIList[PreviousSelectionIndex];
                PreviousIcon.OnCharacterDeselectPlayerIndex(PlayerIndex);
            }
            
            if (AllowRollover)
                CharacterIndex = EHMath.Mod(CharacterIndex, SelectableUIList.Count);
            
            string CharacterId = null;
            EHCharacterIcon CurrentIcon = null;
            CurrentCharacterSelection[PlayerIndex].CharacterIndex = CharacterIndex;
            if (CharacterIndex >= 0 && CharacterIndex < SelectableUIList.Count)
            {
                CurrentIcon = (EHCharacterIcon)SelectableUIList[CharacterIndex];
                CharacterId = CurrentIcon.CharacterId;
            }
            
            EHCharacterData CharacterData = EHGameInstance.Instance.DataTableManager.GetCharacterDataById(CharacterId);
            CharacterInfoList[PlayerIndex].UpdateFromCharacterData(CharacterData);
            CurrentIcon?.OnCharacterSelectPlayerIndex(PlayerIndex);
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

                EHCharacterData CharacterData =
                    EHGameInstance.Instance.DataTableManager.GetCharacterDataById(CharacterId);
                
                switch (SelectionState.PlayerSelectionState)
                {
                    case EPlayerSelectionState.NotSelected:
                        CurrentCharacterSelection[PlayerIndex].ColorIndex = 0;
                        byte ColorIndex = GetNextAvailableColorSelectionIndex(PlayerIndex, 0);
                        SetColorSelection(PlayerIndex, ColorIndex);
                        if (CharacterData.IsLocked && !EHGameInstance.Instance.IsGameModeTypeSelected(EGameModeType.Training))
                        {
                            AssociatedHUD.PlayAudio(EHBaseHUD.EAudioType.Error);
                        }
                        else
                        {
                            SetPlayerSelectionState(PlayerIndex, EPlayerSelectionState.ColorSelection);
                            AssociatedHUD.PlayAudio(EHBaseHUD.EAudioType.Submit);
                            CurrentCharacterIcon.OnCharacterDeselectPlayerIndex(PlayerIndex);
                        }
                        break;
                    case EPlayerSelectionState.ColorSelection:
                        SetPlayerSelectionState(PlayerIndex, EPlayerSelectionState.Confirmed);
                        AssociatedHUD.PlayAudio(EHBaseHUD.EAudioType.Submit);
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
                                        int NewPlayerIndex = (PlayerIndex + 1) % PlayerControllers.Count;
                                        SelectCharacterIndex(0, NewPlayerIndex);
                                        PlayerControllers[SinglePlayerIndex].Index = NewPlayerIndex;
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

        protected void OnRebindKeyPressed(int PlayerIndex)
        {
            FCharacterSelectState SelectionState = CurrentCharacterSelection[PlayerIndex];
            switch (SelectionState.PlayerSelectionState)
            {
                case EPlayerSelectionState.NotSelected:
                    if (EHGameInstance.Instance.GetPlayerInputDeviceByIndex(PlayerIndex) == null) break;
                    EHUIController Controller = PlayerControllers[PlayerIndex];
                    if (Controller != null)
                    {
                        CharacterInfoList[PlayerIndex].OpenPlayerRebindScreen(Controller);
                        CharacterInfoList[PlayerIndex].GetControllerRebindScreen().OnRebindScreenClosed +=
                            OnControllerRebindScreenClosed;
                        SetPlayerSelectionState(PlayerIndex, EPlayerSelectionState.ControllerRebinding);
                    }
                    break;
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
                        PlayerControllers[SinglePlayerIndex].Index = NewPlayerIndex;
                        if (SelectedCount <= 0)
                        {
                            EHGameInstance.Instance.LoadLevel(OnBackLevelToLoad);
                        }
                        SelectCharacterIndex(-1, PlayerIndex, false);
                        int LastCharacterSelection = CurrentCharacterSelection[NewPlayerIndex].CharacterIndex;
                        SelectCharacterIndex(LastCharacterSelection, NewPlayerIndex);
                        SetPlayerSelectionState(PlayerIndex, EPlayerSelectionState.NotSelected);
                        SetPlayerSelectionState(NewPlayerIndex, EPlayerSelectionState.NotSelected);
                        AssociatedHUD.PlayAudio(EHBaseHUD.EAudioType.Cancel);
                    }
                    break;
                case EPlayerSelectionState.ColorSelection:
                    SetPlayerSelectionState(PlayerIndex, EPlayerSelectionState.NotSelected);
                    SelectCharacterIndex(SelectionState.CharacterIndex, PlayerIndex);
                    AssociatedHUD.PlayAudio(EHBaseHUD.EAudioType.Cancel);
                    break;
                case EPlayerSelectionState.Confirmed:
                    CharacterInfoList[PlayerIndex].OnCharacterSelectionCancelled();;
                    CharacterIcon.OnCharacterSelectPlayerIndex(PlayerIndex);
                    SetPlayerSelectionState(PlayerIndex, EPlayerSelectionState.ColorSelection);
                    AssociatedHUD.PlayAudio(EHBaseHUD.EAudioType.Cancel);
                    break;
            }
        }

        private void SetPlayerSelectionState(int PlayerIndex, EPlayerSelectionState PlayerSelectionState, bool ForceUpdate = false)
        {
            FCharacterSelectState SelectionState = CurrentCharacterSelection[PlayerIndex];
            
            SelectionState.PlayerSelectionState = PlayerSelectionState;
            CurrentCharacterSelection[PlayerIndex] = SelectionState;
            CharacterInfoList[PlayerIndex].UpdatePlayerSelectionState(PlayerIndex, PlayerSelectionState);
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
                    AssociatedHUD.PlayAudio(EHBaseHUD.EAudioType.Select);
                    break;
                case EPlayerSelectionState.ColorSelection:
                    if (ControllerInput.X == 0) return;
                    byte UpdateColorIndex = GetNextAvailableColorSelectionIndex(PlayerIndex, ControllerInput.X);
                    SetColorSelection(PlayerIndex, UpdateColorIndex);
                    AssociatedHUD.PlayAudio(EHBaseHUD.EAudioType.Select);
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
                OpponentSelectState.ColorIndex == UpdatedIndex && OpponentSelectState.PlayerSelectionState != EPlayerSelectionState.NotSelected)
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
                case EHUIController.EUIButtonInput.Rebind:
                    OnRebindKeyPressed(PlayerIndex);
                    return;
            }
        }

        public override void OnShowScene()
        {
            base.OnShowScene();
            for (int i = 0; i < CurrentCharacterSelection.Length; ++i)
            {
                SetPlayerSelectionState(i, EPlayerSelectionState.NotSelected, true);
            }
            SetCharacterSelectionState(ECharacterSelectState.Selecting);
            // One frame later either way, after Start has moved the character info to its own canvas
            StartCoroutine(DelayEventOneFrame(ShouldOpenStageSelect ? OpenStageSelect : InitializeControllers));
            ShouldOpenStageSelect = false;
            TitleText.gameObject.SetActive(true);
        }
        
        public override void OnHideScene()
        {
            base.OnHideScene();
            TitleText.gameObject.SetActive(false);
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
            // float TimeToFadeIn = 1;
            // FadeInUI.FadeIn(TimeToFadeIn);
            // yield return new WaitForSeconds(TimeToFadeIn);
            List<FPlayerMatchConfig> PlayerCharacterConfigs = new List<FPlayerMatchConfig>();
            EHMatchConfig PreviousMatchConfig = EHGameInstance.Instance.GameConfig;
            int PlayerIndex = 0;
            foreach (FCharacterSelectState Selection in CurrentCharacterSelection)
            {
                EHCharacterIcon SelectedIcon = (EHCharacterIcon)SelectableUIList[Selection.CharacterIndex];
                FPlayerMatchConfig MatchConfig = default;
                MatchConfig.CharacterId = SelectedIcon.CharacterId;
                MatchConfig.ColorPalette = Selection.ColorIndex;
                if ((PlayerIndex == 0 && EHGameInstance.Instance.Player1InputDevice != null) || 
                    (PlayerIndex == 1 && EHGameInstance.Instance.Player2InputDevice != null))
                {
                    MatchConfig.CharacterController = EHGameInstance.Instance.ControllerCollection.PlayerController;
                }
                else
                {
                    MatchConfig.CharacterController = EHGameInstance.Instance.ControllerCollection.GetAIControllerByCharacterID(MatchConfig.CharacterId);
                }
                ++PlayerIndex;
                PlayerCharacterConfigs.Add(MatchConfig);
            }

            PreviousMatchConfig.PlayerConfigs = PlayerCharacterConfigs.ToArray();
            
            foreach (EHUIController Controller in PlayerControllers)
            {
                Controller.UninitializePlayerInput();
                Controller.OnButtonPressedEvent -= OnButtonEvent;
                Controller.OnDirectionalEvent -= OnJoystickEvent;
            }
            OpenStageSelect();
        }

        private void OpenStageSelect()
        {
            foreach (EHCharacterSelectInfo InfoPanel in CharacterInfoList) InfoPanel.UpdateFromCharacterData(null);
            AssociatedHUD.UninitializeAllPlayerDevices();
            List<InputDevice> InputDevices = new List<InputDevice>();
            if (EHGameInstance.Instance.Player1InputDevice != null)
                InputDevices.Add(EHGameInstance.Instance.Player1InputDevice);
            if (EHGameInstance.Instance.Player2InputDevice != null)
                InputDevices.Add(EHGameInstance.Instance.Player2InputDevice);
            
            AssociatedHUD.InitializePlayerDevices(InputDevices.ToArray());
            AssociatedHUD.PushScene("StageSelect");
        }

        public override void OnBackButtonPressed(bool IsDown, int Index)
        {
            if (IsDown)
            {
                EHGameInstance.Instance.LoadLevel(OnBackLevelToLoad);
            }
        }

        private void OnControllerRebindScreenClosed(int PlayerIndex)
        {
            SetPlayerSelectionState(PlayerIndex, EPlayerSelectionState.NotSelected);
            CharacterInfoList[PlayerIndex].GetControllerRebindScreen().OnRebindScreenClosed -=
                OnControllerRebindScreenClosed;
        }

        private IEnumerator DelayEventOneFrame(UnityAction Action)
        {
            yield return null;
            Action.Invoke();
        }
    }
}