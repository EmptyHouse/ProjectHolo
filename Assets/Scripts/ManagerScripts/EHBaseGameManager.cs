using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A generic script for all managers in our game. Manager scripts should typically be initialized by our GammeOverseer
/// </summary>
public class EHBaseGameManager
{
    /// <summary>
    /// Rollback id, set by EHGameSerializationManager when this is registered (its index in the registration list).
    /// Saved state refers to this object by this id. -1 while not registered.
    /// </summary>
    public int SimId { get; set; } = -1;

    public virtual void Initialize() { }
    public virtual void TickManager () { }
}
