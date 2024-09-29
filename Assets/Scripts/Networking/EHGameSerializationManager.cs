using System.Collections.Generic;
using UnityEngine;
using System;


namespace EmptyHouseGames.ProjectHolo.Network
{

    /// <summary>
    /// This script will keep track of all objects that need to be serialized for rollback. This class is in our Networking Namespace because it is primarily used in the case of online multiplayer.
    /// </summary>
    public class EHGameSerializationManager : EHBaseGameManager
    {
        private List<ISerializable> SerializedObjectList = new List<ISerializable>();
        private List<FStateHolderFrame> StateHolderFrameList = new List<FStateHolderFrame>();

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
            EHStateHolder[] SerializedStateList = new EHStateHolder[SerializedObjectList.Count];
            EHStateHolder StateHolder;
            for (int i = 0; i < SerializedStateList.Length; ++i)
            {
                StateHolder = SerializedObjectList[i].SaveStateHolder();
                if (StateHolder != null)
                {
                    SerializedStateList[i] = ((EHStateHolder)StateHolder.Clone());
                }
                else
                {
                    Debug.LogError("State Was NULL...This shouldn't happen: " + i);
                }
            }
            FStateHolderFrame StateHolderFrame = new FStateHolderFrame()
            {
                Frame = EHGameInstance.Instance.GameState.CurrentFrame,
                StateHolderList = SerializedStateList,
            };
            while (StateHolderFrameList.Count > 20)
            {
                StateHolderFrameList.RemoveAt(0);
            };
            StateHolderFrameList.Add(StateHolderFrame);
        }

        public void ReloadLastSavedGameState()
        {
            if (StateHolderFrameList.Count == 0)
            {
                return;
            }
            ReloadSavedGameStateAtFrame(StateHolderFrameList[0].Frame);
        }

        public void ReloadSavedGameStateAtFrame(int Frame)
        {
            
            foreach (FStateHolderFrame SavedFrame in StateHolderFrameList)
            {
                if (SavedFrame.Frame == Frame)
                {
                    for (int i = 0; i < SerializedObjectList.Count; ++i)
                    {
                        if (i < SavedFrame.StateHolderList.Length)
                        {
                            SerializedObjectList[i].LoadStateHolder((EHStateHolder)SavedFrame.StateHolderList[i].Clone());
                        }
                        else
                        {
                            SerializedObjectList[i].LoadStateHolder(null);
                        }
                    }
                    return;
                }
            }
        }
        
        public void ClearStatesAtFrame(int Frame)
        {
            while (StateHolderFrameList.Count > 0 && Frame >= StateHolderFrameList[0].Frame)
            {
                StateHolderFrameList.RemoveAt(0);
            }
        }

        public void AddSerializable(ISerializable Serializable)
        {
            if (Serializable != null)
            {
                SerializedObjectList.Add(Serializable);
            }
        }

        public void RemoveSerializable(ISerializable SerializableObject)
        {
            if (SerializableObject != null)
            {
                SerializedObjectList.Remove(SerializableObject);
            }
        }
        
        private struct FStateHolderFrame
        {
            public EHStateHolder[] StateHolderList;
            public int Frame;
        }
        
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