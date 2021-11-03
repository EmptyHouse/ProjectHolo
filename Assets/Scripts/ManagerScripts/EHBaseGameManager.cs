using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A generic script for all managers in our game. Manager scripts should typically be initialized by our GammeOverseer
/// </summary>
public class EHBaseGameManager
{
    public virtual void Initialize(GameConfig gameConfig) { }
    public virtual void Tick() { }

}
