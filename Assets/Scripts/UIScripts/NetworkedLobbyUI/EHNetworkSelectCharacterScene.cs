using EmptyHouseGames.ProjectHolo;
using EmptyHouseGames.ProjectHolo.UI;
using UnityEngine;
using UnityEngine.UI;

public class EHNetworkSelectCharacterScene : EHBaseScene
{
    private EHCharacterPreview CharacterPreview;
    [SerializeField] private EHSettingsOption CharacterSelect;
    [SerializeField] private EHSettingsOption ColorSelect;
    [SerializeField] private Image HighlightImage;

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
        
    }
    
    protected override void SelectUIElement(int SelectableIndex, bool ForceSelect = false)
    {
        base.SelectUIElement(SelectableIndex, ForceSelect);
        HighlightImage.rectTransform.localPosition =
            new FVector2(0, GetCurrentlySelectedUI().transform.localPosition.y);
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

    public override void OnBackButtonPressed(bool IsDown, int Index)
    {
        base.OnBackButtonPressed(IsDown, Index);
        PopMe();
        CharacterSelect.SaveValue();
        ColorSelect.SaveValue();
    }
}
