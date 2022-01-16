using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using System;
using EmptyHouseGames.ProjectHolo.Collections;

/// <summary>
/// A Time Manager that will tick with the GameMode every frame. If there is no game mode in the scene the time manager will not be present
/// </summary>
public class EHWorldTimeManager : MonoBehaviour, ITickable, ISerializable
{
    public class WorldTimerState : EHStateHolder
    {
        public FWorldTimerNode[] TimedEventNodeList;
        // Add in a list of world timer events
    }

    private WorldTimerState worldTimerState = new WorldTimerState();
    private EHPriorityQueue<FWorldTimerNode> TimedEventNodeList = new EHPriorityQueue<FWorldTimerNode>();

    #region override methods
    public void Tick()
    {
        if (!TimedEventNodeList.IsEmpty())
        {
            if (TimedEventNodeList.Peek().EndFrame > EHGameInstance.Instance.GameState.TotalTicksForMatch)
            {
                return;
            }
            else
            {
                FWorldTimerNode Node = TimedEventNodeList.Pop();
                Node.OnTimerEndEvent.Invoke();
            }
        }
    }

    private bool UpdateNode()
    {

        return false;
    }

    public MonoBehaviour BaseBehaviour { get { return this; } }

    public EHStateHolder SaveStateHolder()
    {
        worldTimerState.TimedEventNodeList = TimedEventNodeList.ToArray();
        return worldTimerState;
    }

    public void LoadStateHolder(EHStateHolder ReloadState)
    {
        worldTimerState = (WorldTimerState)ReloadState;
        TimedEventNodeList.Clear();
        for (int i = 0; i < worldTimerState.TimedEventNodeList.Length; ++i)
        {
            TimedEventNodeList.Push(worldTimerState.TimedEventNodeList[i]);
        }
    }
    #endregion override methods

    #region timer functions

    public void SetTimedEvent(float TimerInSeconds, Action OnTimerEndEvent)
    {
        FWorldTimerNode Node = new FWorldTimerNode()
        {
            EndFrame = EHGameInstance.Instance.GameState.CurrentFrame + Mathf.RoundToInt(TimerInSeconds/ EHTime.FixedDeltaTime),
            OnTimerEndEvent = OnTimerEndEvent,
        };

    }

    //
    public void CancelTimedEvent()
    {

    }

    private void OnTimedEventComplete()
    {

    }
    #endregion timer functions
}

public struct FWorldTimerNode : IComparable
{
    public int EndFrame;
    public Action OnTimerEndEvent;

    public int CompareTo(object obj)
    {
        if ((obj == null) || !(obj is FWorldTimerNode))
        {
            return -1;
        }
        return EndFrame - ((FWorldTimerNode)obj).EndFrame;
    }
}