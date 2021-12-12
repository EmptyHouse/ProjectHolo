using UnityEngine;

public class EHWorldTable : EHDataTable<EHWorldDataRow>
{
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
}

public class EHWorldDataRow : EHTableRow
{
    public byte WorldId;
    public string DisplayName;
    public SceneField SceneToLoad;
    public Sprite PreviewIcon;
}
