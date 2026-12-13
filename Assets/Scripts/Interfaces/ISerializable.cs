using EmptyHouseGames.ProjectHolo.Network;

/// <summary>
/// An object whose state is saved and restored by rollback. Register it with EHLocalGameMode.AddSerializable (anything
/// created with InstantiateObject is registered automatically). See Docs/RollbackStateSaving.md.
/// </summary>
public interface ISerializable
{
    /// <summary>
    /// Rollback id: this object's index in EHGameSerializationManager's registration list, set when it is registered
    /// (-1 while not registered). Registration happens in the same order every run and on every machine, so saved
    /// state can refer to other objects by this id. Implement as: public int SimId { get; set; } = -1;
    /// </summary>
    public int SimId { get; set; }

    /// <summary>
    /// Writes everything that can change during a match. Must not change any state.
    /// </summary>
    public void WriteState(EHStateWriter Writer);

    /// <summary>
    /// Reads what WriteState wrote, in the same order, straight into the live object. It runs for every object before any
    /// IPostLoadSerializable, so values that depend on other objects having loaded belong in OnAllStatesLoaded.
    /// </summary>
    public void ReadState(EHStateReader Reader);
}

/// <summary>
/// Marks a serializable whose state is only for display (UI). The rollback test doesn't report differences in it.
/// </summary>
public interface IRollbackTestIgnored
{
}

/// <summary>
/// Optional. Implement on an ISerializable that needs to fix something up after every object has been loaded, for
/// example values that another object's ReadState overwrites (the Animator writing animated fields).
/// </summary>
public interface IPostLoadSerializable
{
    public void OnAllStatesLoaded();
}
