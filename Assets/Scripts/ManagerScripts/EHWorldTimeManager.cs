using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using EmptyHouseGames.ProjectHolo.Network;
using UnityEngine.Events;
using System;
using EmptyHouseGames.ProjectHolo.Collections;

namespace EmptyHouseGames.ProjectHolo.Managers
{
    /// <summary>
    /// A Time Manager that will tick with the GameMode every frame. If there is no game mode in the scene the time manager will not be present
    /// </summary>
    public class EHWorldTimeManager : MonoBehaviour, ITickable, ISerializable, IRollbackState
    {
        /// <summary>
        /// Rollback id, set by EHGameSerializationManager when this is registered (its index in the registration list).
        /// Saved state refers to this object by this id. -1 while not registered.
        /// </summary>
        public int SimId { get; set; } = -1;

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
                if (TimedEventNodeList.Peek().EndFrame > EHGameState.TotalTicksForMatch)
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

        public MonoBehaviour BaseBehaviour { get { return this; } }

        public bool UsesBinaryState => true;

        public void WriteState(EHStateWriter Writer)
        {
            // SetTimedEvent is unfinished and never adds a timer, so there is nothing to save yet
            if (!TimedEventNodeList.IsEmpty())
            {
                Debug.LogError("EHWorldTimeManager: timers are not saved for rollback yet. Add them to WriteState/ReadState.");
            }
        }

        public void ReadState(EHStateReader Reader)
        {
            TimedEventNodeList.Clear();
        }

        // Legacy holder path. Not used while UsesBinaryState is true; removed when the migration is finished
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
                EndFrame = EHGameInstance.Instance.GameState.r_CurrentFrame + Mathf.RoundToInt(TimerInSeconds/ EHTime.FixedDeltaTime),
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
}