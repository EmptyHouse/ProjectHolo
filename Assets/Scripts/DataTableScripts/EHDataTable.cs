using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHDataTable<T> : ScriptableObject where T : EHTableRow 
{
    public T[] Rows;
    private Dictionary<string, T> DataTableEntries;

    public virtual void IntializeTable()
    {
        foreach (T Row in Rows)
        {
            DataTableEntries.Add(Row.RowId, Row);
        }
    }
}

[System.Serializable]
public class EHTableRow
{
    [SerializeField]
    private string Id;
    public string RowId { get { return Id; } }
}
