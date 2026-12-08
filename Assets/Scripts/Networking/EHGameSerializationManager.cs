using System.Collections.Generic;
using UnityEngine;
using System;

using EmptyHouseGames.ProjectHolo.Collections;
using EmptyHouseGames.ProjectHolo.Managers;


namespace EmptyHouseGames.ProjectHolo.Network
{
    struct FSerializableData
    {
        public ISerializable Serializable;
        public int FrameAdded;
    }

    
    
    /// <summary>
    /// This script will keep track of all objects that need to be serialized for rollback. This class is in our Networking Namespace because it is primarily used in the case of online multiplayer.
    /// </summary>
    public class EHGameSerializationManager : EHBaseGameManager
    {
        private List<FSerializableData> SerializedObjectList = new List<FSerializableData>();
        private EHLinkedList<FStateHolderFrame> StateHolderLinkedList = new EHLinkedList<FStateHolderFrame>();

        /// <summary>
        /// Initializes our Game Serialization Manager. Note that it will do a search for all monobehaviour objects in the scene. So you will need to manually add
        /// all other non monobehaviour objects here. An Example of this will be the gamestate that needs to be added to our serialization manger.
        /// </summary>
        public override void Initialize()
        {
            base.Initialize();
        }

        public void SaveGameState()
        {
            object[] SerializedStateList = new object[SerializedObjectList.Count];
            EHStateHolder StateHolder;
            for (int i = 0; i < SerializedStateList.Length; ++i)
            {
                StateHolder = SerializedObjectList[i].Serializable.SaveStateHolder();
                if (StateHolder != null)
                {
                    SerializedStateList[i] = StateHolder.Clone();
                }
                else
                {
                    Debug.LogError("State Was NULL...This shouldn't happen: " + i);
                }
            }
            FStateHolderFrame StateHolderFrame = new FStateHolderFrame()
            {
                Frame = EHGameInstance.Instance.GameState.r_CurrentFrame,
                StateHolderList = SerializedStateList,
            };
            
            StateHolderLinkedList.AddNodeFirst(StateHolderFrame);
        }

        public void ReloadLastSavedGameState()
        {
            if (StateHolderLinkedList.IsEmpty())
            {
                return;
            }
            ReloadSavedGameStateAtFrame(StateHolderLinkedList.Head.Value.Frame);
        }

        public void ReloadSavedGameStateAtFrame(int Frame)
        {
            DeleteSerializableAtFrame(Frame);
            EHLinkedListNode<FStateHolderFrame> CurrentStateNode = StateHolderLinkedList.Head;
            while (CurrentStateNode != null)
            {
                if (CurrentStateNode.Value.Frame == Frame)
                {
                    FStateHolderFrame SavedFrame = CurrentStateNode.Value;
                    for (int i = 0; i < SerializedObjectList.Count; ++i)
                    {
                        if (i < SavedFrame.StateHolderList.Length)
                        {
                            SerializedObjectList[i].Serializable.LoadStateHolder((EHStateHolder)SavedFrame.StateHolderList[i]);
                        }
                        else
                        {
                            SerializedObjectList[i].Serializable.LoadStateHolder(null);
                        }
                    }

                    StateHolderLinkedList.RemoveNode(CurrentStateNode);
                    return;
                }
                CurrentStateNode = CurrentStateNode.Next;
            }
        }
        
        public void ClearStatesAtFrame(int Frame)
        {
            EHLinkedListNode<FStateHolderFrame> Node = StateHolderLinkedList.Head;
            while (Node != null)
            {
                if (Node.Value.Frame == Frame)
                {
                    StateHolderLinkedList.RemoveNode(Node);
                    return;
                }
            }
        }

        public void AddSerializable(int Frame, ISerializable Serializable)
        {
            if (Serializable != null)
            {
                SerializedObjectList.Add(new FSerializableData()
                {
                    FrameAdded = Frame,
                    Serializable = Serializable
                });
            }
        }

        public void DeleteSerializableAtFrame(int Frame)
        {
            for (int i = SerializedObjectList.Count - 1; i >= 0; --i)
            {
                if (SerializedObjectList[i].FrameAdded >= Frame)
                {
                    SerializedObjectList.RemoveAt(i);
                }
                else return;
            }
        }
        
        private struct FStateHolderFrame
        {
            public object[] StateHolderList;
            public int Frame;
        }

        public int DebugSerializedObjectCount() => SerializedObjectList.Count;
    }
}

/// <summary>
/// Our base state holder class. Primitive members are safe to store in our state holder, but be very careful about how you
/// approach storing object references. References that may not exist and need to be restored or instantiated objects that
/// may be changed over the course of the game before rollback can take place may effect the outcome of our player rollback
/// </summary>
public class EHStateHolder : ICloneable
{
    public int FrameCreated;
    
    public object Clone()
    {
        return this.MemberwiseClone();
    }
}