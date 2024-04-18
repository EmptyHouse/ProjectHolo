using System.Collections;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo.UI;
using UnityEngine;

public class EHNetworkSelectCharacterScene : EHBaseScene
{
    private EHCharacterPreview CharacterPreview;
    [SerializeField] private EHSettingsOption CharacterSelect;
    [SerializeField] private EHSettingsOption ColorSelect;

    protected override void Awake()
    {
        base.Awake();
        CharacterPreview = FindObjectOfType<EHCharacterPreview>(true);
        
        foreach (EHSelectableUI Option in SelectableUIList)
        {
            if (Option is EHSettingsOption)
            {
                ((EHSettingsOption) Option).OnSelectionChanged += OnSettingUpdated;
            }
        }

        CharacterPreview.gameObject.SetActive(false);
    }

    public override void OnShowScene()
    {
        base.OnShowScene();
        CharacterPreview?.gameObject.SetActive(true);
        UpdatePreviewCharacter();
    }

    public override void OnHideScene()
    {
        base.OnHideScene();
        CharacterPreview?.gameObject.SetActive(false);
        CharacterSelect.SaveValue();
        ColorSelect.SaveValue();
    }

    public void OnSettingUpdated()
    {
        UpdatePreviewCharacter();;
    }

    private void UpdatePreviewCharacter()
    {
        EHCharacterData CharacterData =
            EHGameInstance.Instance.DataTableManager.GetCharacterDataByCharacterType((ECharacterType)CharacterSelect.GetCurrentIndex());
        if (CharacterData == null)
        {
            Debug.LogWarning("Invalid Character Id Set");
        }

        if (CharacterPreview)
        {
            CharacterPreview.UpdateCharacterPreview(CharacterData.Id);
            CharacterPreview.SetCharacterColorPalette(ColorSelect.GetCurrentIndex());
        }
    }
}
