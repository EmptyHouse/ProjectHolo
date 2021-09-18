using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public interface ISaveState
{
    /// <summary>
    /// All Properties that will need to be saved for rollback should be saved in this function
    /// </summary>
    public void SaveState();

    /// <summary>
    /// Load all properties from last save state
    /// </summary>
    public void LoadLastSaveState();
}
