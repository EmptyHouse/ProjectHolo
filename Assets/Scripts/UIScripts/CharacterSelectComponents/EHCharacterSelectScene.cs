using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHCharacterSelectScene : EHBaseScene
{
    private List<EHCharacterPreview> CharacterPreviewList = new List<EHCharacterPreview>();

    #region monobehaviour methods
    protected override void Awake()
    {
        base.Awake();
        EHCharacterPreview[] WorldCharacterPreviews = GameObject.FindObjectsOfType<EHCharacterPreview>();
        if (WorldCharacterPreviews.Length != 0)
        {
            CharacterPreviewList.AddRange(WorldCharacterPreviews);
        }
        else
        {
            Debug.LogWarning("Debug Preview Actors NOT Found");
        }
    }
    #endregion monobehaviour methods

    #region override methods
    protected override void SelectUIElement(int SelectableIndex)
    {
        base.SelectUIElement(SelectableIndex);
        if (CharacterPreviewList.Count > 0)
        {
            string CharacterId = ((EHCharacterIcon)SelectableUIList[SelectableIndex]).CharacterId; ;
            if (!string.IsNullOrEmpty(CharacterId))
            {
                CharacterPreviewList[0].UpdateCharacterPreview(CharacterId);
            }
        }
    }
    #endregion override methods
}
