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
/// <summary>
/// Marks a serializable whose state is only for display (UI). The rollback test doesn't report differences in it.
/// </summary>
public interface IRollbackTestIgnored
{
}

public interface IPostLoadSerializable
{
    public void OnAllStatesLoaded();
}
