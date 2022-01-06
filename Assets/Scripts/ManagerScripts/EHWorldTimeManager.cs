using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using System;

/// <summary>
/// A Time Manager that will tick with the GameMode every frame. If there is no game mode in the scene the time manager will not be present
/// </summary>
public class EHWorldTimeManager : MonoBehaviour, ITickable, ISerializable
{
    public class WorldTimerState : EHStateHolder
    {
        public List<FWorldTimerNode> TimedEventNodeList = new List<FWorldTimerNode>();
        // Add in a list of world timer events
    }

    public WorldTimerState worldTimerState = new WorldTimerState();
    private List<FWorldTimerNode> TimedEventNodeList = new List<FWorldTimerNode>();

    #region override methods
    public void Tick()
    {
        if (TimedEventNodeList.Count > 0)
        {
           for (int i = 0; i < TimedEventNodeList.Count; i++)
            {
            }
        }
    }

    public MonoBehaviour BaseBehaviour { get { return this; } }

    public EHStateHolder SaveStateHolder()
    {
        throw new System.NotImplementedException();
    }

    public void LoadStateHolder(EHStateHolder ReloadState)
    {
        throw new System.NotImplementedException();
    }
    #endregion override methods

    #region timer functions
    public void SetTimedEvent(float TimerInSeconds, Action OnTimerEndEvent)
    {
        FWorldTimerNode Node = new FWorldTimerNode()
        {
            TimeRemaining = TimerInSeconds,
            OnTimerEndEvent = OnTimerEndEvent,
        };

    }

    #endregion timer functions
}

public struct FWorldTimerNode
{
    public float TimeRemaining;
    public Action OnTimerEndEvent;
}