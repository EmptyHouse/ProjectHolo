using EmptyHouseGames.ProjectHolo.Library;
using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.UI.HUD;
using EmptyHouseGames.ProjectHolo.UI.Shared;
using UnityEngine.UI;
using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.UI.Lobby
{
    public class EHMainMenuScene : EHBaseScene
    {
        [SerializeField] private SceneField OnlineLobbyScene;
    
        [SerializeField]
        private FMainMenuOptionData[] SelectableOptionData;
    
        [SerializeField]
        private EHLocalizedTextComponent SelectionDescText;

        [SerializeField]
        private Image OptionIcon;
    
        [SerializeField]
        private SceneField OnBackScene;

        [SerializeField] private EHSelectableUI ExtrasButton;

        private FVector2Int LastDirectionalInput;

        #region button events

        protected override void Start()
        {
            base.Start();
            SelectUIElement(0, true);
            if (EHReplayListScene.ShouldReopenAfterReplay()) ReopenReplayList();
        }

        // Back where the replay was picked: the list, over Extras, over this menu
        private void ReopenReplayList()
        {
            SelectUIElement(SelectableUIList.IndexOf(ExtrasButton), true);
            OnExtrasPressed();
            ((EHExtrasScene)AssociatedHUD.FindSceneByName("Extras")).OpenReplayList();
        }

        protected override void SelectUIElement(int SelectableIndex, bool ForceSelect = false)
        {
            base.SelectUIElement(SelectableIndex, ForceSelect);
            if (CurrentSelectableIndex >= 0 && CurrentSelectableIndex < SelectableOptionData.Length)
            {
                // if (OptionIcon != null)
                // {
                //     OptionIcon.sprite = SelectableOptionData[CurrentSelectableIndex].OptionImage;
                // }
                SelectionDescText.SetText(SelectableOptionData[CurrentSelectableIndex].OptionText);
            }
        }
    
    

        public void OnLocalGamePressed()
        {
            AssociatedHUD.PushScene("ControllerSelect");
            EHGameInstance.Instance.GameConfig.GameModeType = EGameModeType.Local;
        }

        public void OnTrainingGamePressed()
        {
            AssociatedHUD.PushScene("ControllerSelect");
            EHGameInstance.Instance.GameConfig.GameModeType = EGameModeType.Training;
        }
        public void OnExtrasPressed()
        {
            AssociatedHUD.PushScene("Extras");
        }

        public void OnNetworkedGamePressed()
        {
            AssociatedHUD.PushScene("Multiplayer");
        }

        public void OnSettingsPressed()
        {
            AssociatedHUD.PushScene("Settings");
        }

        public void OnExitGamePressed()
        {
            Application.Quit();
        }

        public void OnOnlinePressed()
        {
            EHGameInstance.Instance.LoadLevel(OnlineLobbyScene);
            EHGameInstance.Instance.Player1InputDevice = AssociatedHUD.UIPlayerController.LastUsedDevice;
            EHGameInstance.Instance.Player2InputDevice = AssociatedHUD.UIPlayerController.LastUsedDevice;
            EHGameInstance.Instance.GameConfig.GameModeType = EGameModeType.Networked;
        }
        #endregion button events

        public override void OnBackButtonPressed(bool IsDown, int Index)
        {
            base.OnBackButtonPressed(IsDown, Index);
            if (IsDown)
            {
                EHGameInstance.Instance.LoadLevel(OnBackScene);
            }
        }

        public override void OnCreditsButtonPressed(bool IsDown, int Index)
        {
            base.OnCreditsButtonPressed(IsDown, Index);
            AssociatedHUD.PushScene("Credits");
        }

        public override void OnDirectionalInput(FVector2Int InputDirection, int Index)
        {
            FVector2Int InputToCheck = InputDirection;
            // if (LastDirectionalInput.X != InputDirection.X)
            // {
            //     InputToCheck.X = InputDirection.X;
            // }
            //
            // if (LastDirectionalInput.Y != InputDirection.Y)
            // {
            //     InputToCheck.Y = InputDirection.Y;
            // }
            LastDirectionalInput = InputDirection;
            if (InputToCheck == FVector2Int.Zero)
            {
                return;
            }

            EHButtonLobby CurrentUI = (EHButtonLobby)GetCurrentlySelectedUI();
            EHSelectableUI NewSelectableUI = CurrentUI.GetSelectableUIInDirection(InputToCheck);
            for (int i = 0; i < SelectableUIList.Count; ++i)
            {
                if (SelectableUIList[i] == NewSelectableUI)
                {
                    SelectUIElement(i);
                    return;
                }
            }
        }

        [System.Serializable]
        private struct FMainMenuOptionData
        {
            public FText OptionText;
            public Sprite OptionImage;
        }
    }
}