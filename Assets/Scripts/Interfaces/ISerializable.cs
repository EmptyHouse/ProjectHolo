using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public interface ISerializable
{
    /// <summary>
    /// Rollback id: this object's index in EHGameSerializationManager's registration list, set when it is registered
    /// (-1 while not registered). Registration happens in the same order every run and on every machine, so saved
    /// state can refer to other objects by this id. Implement as: public int SimId { get; set; } = -1;
    /// </summary>
    public int SimId { get; set; }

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
