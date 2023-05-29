using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class EHStageSelectScene : EHBaseScene
{
    [SerializeField]
    private Image StagePreivewImage;
    [SerializeField]
    private TMP_Text StageNameText;

    [SerializeField] 
    private FadeInUI FadeInUI;

    private bool IsTransitioning;

    public override void OnShowScene()
    {
        base.OnShowScene();
        UpdateStagePreview();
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
        StageNameText.text = StageData.DisplayName;
    }

    public override void OnSubmitButtonPressed(bool IsDown)
    {
        base.OnSubmitButtonPressed(IsDown);
        if (IsTransitioning) return;
        if (IsDown)
        {
            StartCoroutine(TransitionFromSelectToGameCoroutine());
        }
    }
    
    public override void OnBackButtonPressed(bool IsDown)
    {
        base.OnBackButtonPressed(IsDown);
        if (IsTransitioning) return;
        PopMe();
    }
    
    private IEnumerator TransitionFromSelectToGameCoroutine()
    {
        IsTransitioning = true;
        yield return new WaitForSeconds(.6f);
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
        }

        EHMatchConfig MatchConfig = EHGameInstance.Instance.GameConfig;

        EHGameModeDataRow GameModeData =
            EHGameInstance.Instance.DataTableManager.GetGameModeSceneFromId(MatchConfig.GameModeType);
        EHGameInstance.Instance.LoadLevel(GameModeData.GameSceneToLoad, StageData.SceneToLoad);
    }
}
