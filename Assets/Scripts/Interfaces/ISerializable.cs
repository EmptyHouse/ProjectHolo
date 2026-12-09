using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public interface ISerializable
{
    public EHStateHolder SaveStateHolder();
    public void LoadStateHolder(EHStateHolder ReloadState);
}

/// <summary>
/// Optional. Implement on an ISerializable that needs to fix something up after every object has been loaded, for
/// example values that another object's LoadStateHolder overwrites (the Animator writing animated fields).
/// </summary>
public interface IPostLoadSerializable
{
    public void OnAllStatesLoaded();
}
