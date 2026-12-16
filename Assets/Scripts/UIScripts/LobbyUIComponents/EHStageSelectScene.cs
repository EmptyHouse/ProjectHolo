using System.Collections;
using EmptyHouseGames.ProjectHolo.DataTables;
using UnityEngine;
using UnityEngine.UI;

using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.UI.CharacterSelect;
using EmptyHouseGames.ProjectHolo.UI.HUD;

namespace EmptyHouseGames.ProjectHolo.UI.Lobby
{
    public class EHStageSelectScene : EHBaseScene
    {
        [SerializeField]
        private Image StagePreivewImage;
        [SerializeField]
        private EHLocalizedTextComponent StageNameText;

        [SerializeField] 
        private EHFadeInUI FadeInUI;

        private bool IsTransitioning;

        public override void OnShowScene()
        {
            base.OnShowScene();
            UpdateStagePreview();
        }

        public override void OnHideScene()
        {
            base.OnHideScene();
            EHSelectableUI SelectedUI = GetCurrentlySelectedUI();
            SelectedUI?.OnDeselected();
        }

        protected override void SelectUIElement(int SelectableIndex, bool ForceSelect = false)
        {
            if (IsTransitioning) return;
            base.SelectUIElement(SelectableIndex, ForceSelect);
            UpdateStagePreview();
        }

        private void UpdateStagePreview()
        {
            EHStageSelectButton StageSelectButton = (EHStageSelectButton) GetCurrentlySelectedUI();
            if (StageSelectButton == null) return;

            EHWorldDataRow StageData = EHGameInstance.Instance.DataTableManager.GetWorldDataById(StageSelectButton.StageId);
            if (StageData == null) return;

            StagePreivewImage.sprite = StageData.PreviewIconLarge;
            StageNameText.SetText(StageData.DisplayName);
        }

        public override void OnSubmitButtonPressed(bool IsDown, int Index)
        {
            if (IsTransitioning) return;
            base.OnSubmitButtonPressed(IsDown, Index);
            if (IsDown)
            {
                StartCoroutine(TransitionFromSelectToGameCoroutine());
            }
        }
    
        public override void OnBackButtonPressed(bool IsDown, int Index)
        {        
            if (IsTransitioning) return;
            base.OnBackButtonPressed(IsDown, Index);
            PopMe();
        }
    
        private IEnumerator TransitionFromSelectToGameCoroutine()
        {
            IsTransitioning = true;
            float TimeToFadeIn = 1;
            FadeInUI.FadeIn(TimeToFadeIn);
            yield return new WaitForSeconds(TimeToFadeIn);
        
            
            // Load in map here
            EHStageSelectButton SelectButton = (EHStageSelectButton) GetCurrentlySelectedUI();
            EHWorldDataRow StageData = EHGameInstance.Instance.DataTableManager.GetWorldDataById(EHGameInstance.Instance.GameConfig.WorldId = SelectButton.StageId);
            if (StageData == null)
            {
                yield break;
            }
            // If there is no valid scene associated with the level, it is assumed to be a random stage
            if (StageData.SceneToLoad == null)
            {
                EHWorldTable WorldDataTable = EHGameInstance.Instance.DataTableManager.GetWorldDataTable();
                StageData = WorldDataTable.GetRandomValidStage();
                EHGameInstance.Instance.GameConfig.WorldId = StageData.Id;
            }

            EHMatchConfig MatchConfig = EHGameInstance.Instance.GameConfig;

            EHGameModeDataRow GameModeData =
                EHGameInstance.Instance.DataTableManager.GetGameModeSceneFromId(MatchConfig.GameModeType);
            EHGameInstance.Instance.LoadLevel(GameModeData.GameSceneToLoad, StageData.SceneToLoad);
        }
    }
}