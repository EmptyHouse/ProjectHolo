using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

public class EHStageSelectButton : EHButton
{
    [SerializeField]
    private string stageId;

    public string StageId => stageId;

    protected override void Start()
    {
        base.Start();
        UpdateButtonFromStageId();
    }

    public void UpdateButtonFromStageId()
    {
        EHWorldDataRow StageData = EHGameInstance.Instance.DataTableManager.GetWorldDataById(stageId);
        if (StageData == null)
        {
            Debug.LogWarning("No World Data Was Found for StageId");
            return;
        }
        UI_ButtonImage.sprite = StageData.PreviewIcon;
    }

    public override void OnSelected()
    {
        base.OnSelected();
        UI_ButtonImage.color = Color.white;
    }

    public override void OnDeselected()
    {
        base.OnDeselected();
        UI_ButtonImage.color = new Color(.5f, .5f, .5f, 1);
    }
}
