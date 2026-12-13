using System.Collections;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.UI.HUD;
using EmptyHouseGames.ProjectHolo.UI.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EmptyHouseGames.ProjectHolo.UI.Game
{
    public class EHPauseScreen : EHBaseScene
    {
        [SerializeField] private Image Highlight;
        [SerializeField] private SceneField MainMenuScene;

        [SerializeField] private TMP_Text PlayerText;
        [SerializeField] private RectTransform PauseCursor;

        [Header("Training Values")] 
        [SerializeField] private EHUIInputKey[] TrainingInputKeys;


        private int CachedPlayerNum;

        private bool CantUnpause = false;
        private EHUIOverlay Overlay;

        protected override void Awake()
        {
            base.Awake();
            gameObject.SetActive(false);
            Overlay = GetComponentInParent<EHUIOverlay>();

        }

        public override void OnShowScene()
        {
            base.OnShowScene();
            CantUnpause = true;
            StartCoroutine(WaitToUnpauseAfterOneFrame());
            List<InputDevice> Inputs = new List<InputDevice>();
            AssociatedHUD.PlayAudio(EHBaseHUD.EAudioType.Submit);
            Overlay.SetUnderlayImageVisible(true);
        }

        public void AssignPlayerControllerFromPlayerNum(int PlayerNum)
        {
            CachedPlayerNum = PlayerNum;
            InputDevice Device = EHGameInstance.Instance.GetPlayerInputDeviceByIndex(PlayerNum - 1);
            AssociatedHUD.UIPlayerController.InitializePlayerInput(new InputDevice[] {Device});
            PlayerText.text = $"P{PlayerNum}";
            foreach (EHUIInputKey InputKey in TrainingInputKeys)
            {
                InputKey.SetControllerTypeByPlayerIndex(PlayerNum);
            }
        }

        public override void OnBackButtonPressed(bool IsDown, int Index)
        {
            base.OnBackButtonPressed(IsDown, Index);
            OnResumePressed();
        }

        public override void OnConfirmButtonPressed(bool IsDown, int Index)
        {
            if (CantUnpause) return;
            base.OnConfirmButtonPressed(IsDown, Index);
            OnResumePressed();
        }

        public override void OnHideScene()
        {
            base.OnHideScene();
        
            AssociatedHUD.UIPlayerController.UninitializePlayerInput();
            AssociatedHUD.PlayAudio(EHBaseHUD.EAudioType.Cancel);
            Overlay.SetUnderlayImageVisible(false);
        }

        protected override void SelectUIElement(int SelectableIndex, bool ForceSelect = false)
        {
            base.SelectUIElement(SelectableIndex, ForceSelect);
            EHSelectableUI CurrentUI = GetCurrentlySelectedUI();
            if (CurrentUI)
            {
                PauseCursor.position = CurrentUI.transform.position;
            }
        }

        public void OnResumePressed()
        {
            StartCoroutine(ResumeAfterOneFrame());
        }

        public void OnCommandUIButtonPressed()
        {
            AssociatedHUD.PushScene("Command");
            EHBaseScene Scene = AssociatedHUD.FindSceneByName("Command");
            if (Scene != null) ((EHCommandScene) Scene).SetPlayerControllerNum(CachedPlayerNum-1);
        }

        public void OnSettingsPressed()
        {
            AssociatedHUD.PushScene("Settings");
        }

        public void OnTrainingSettingsPressed()
        {
            AssociatedHUD.PushScene("TrainingSettings");
        }

        public void OnQuitPressed()
        {
            EHGameInstance.Instance.LoadLevel(MainMenuScene);
        }

        private IEnumerator ResumeAfterOneFrame()
        {
            yield return null;
            EHLocalGameMode LocalGameMode = (EHLocalGameMode) EHGameInstance.Instance.GameMode;
            LocalGameMode.PauseGame(CachedPlayerNum);
        }

        private IEnumerator WaitToUnpauseAfterOneFrame()
        {
            yield return null;
            CantUnpause = false;
        }
    }
}