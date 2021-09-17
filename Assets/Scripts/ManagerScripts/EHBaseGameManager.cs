using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A generic script for all managers in our game. Manager scripts should typically be initialized by our GammeOverseer
/// </summary>
public class EHBaseGameManager
{
    protected EHMainGameOverseer Overseer;


    public virtual void Initialize(EHMainGameOverseer Overseer) { this.Overseer = Overseer; }
    public virtual void Tick() { }

}
