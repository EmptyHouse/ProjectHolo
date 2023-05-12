using System;
using UnityEngine;

[CreateAssetMenu(fileName = "WorldTable", menuName = "ScriptableObjects/WorldTable", order = 1)]
public class EHWorldTable : EHDataTable<EHWorldDataRow>
{
    private void OnValidate()
    {
        if (Application.isPlaying) return;
        
        foreach (EHWorldDataRow Row in Rows)
        {
            if (Row.Id == null) continue;
            
            Row.WorldId = WorldNameToId(Row.Id);
        }
    }

    public EHWorldDataRow GetWorldDataById(byte WorldId)
    {
        foreach (EHWorldDataRow Row in Rows)
        {
            if (Row != null && Row.WorldId == WorldId)
            {
                return Row;
            }
        }
        return null;
    }

    public static byte WorldNameToId(string WorldName)
    {
        return (byte) (WorldName.GetHashCode() % (byte.MaxValue + 1));
    }
}

[System.Serializable]
public class EHWorldDataRow : EHTableRow
{
    [SerializeField, HideInInspector] 
    public byte WorldId;
    [Tooltip("The display name that will appear in the selection screen UI")]
    public string DisplayName;
    [Tooltip(("The background game scene that will be loaded for this world Id"))]
    public SceneField SceneToLoad;
    [Tooltip("The preview icon that will appear in the world selection UI")]
    public Sprite PreviewIcon;
    [Tooltip("Determines if the world is allowed to be selected")]
    public bool IsSceneValid;
}
