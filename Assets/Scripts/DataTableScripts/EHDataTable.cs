using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHDataTable<T> : ScriptableObject where T : EHTableRow 
{
    [SerializeField]
    protected T[] Rows = new T[0];

    public virtual void InitializeTable()
    { 
    }

    public T FindRow(string Id)
    {
        foreach (T Row in Rows)
        {
            if (Row.Id == Id) return Row;
        }
        return null;
    }
}

[System.Serializable]
public class EHTableRow
{
    public string Id;
}
