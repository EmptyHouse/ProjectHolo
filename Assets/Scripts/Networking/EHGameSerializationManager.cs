using System.Collections.Generic;
using UnityEngine;
using System;

using EmptyHouseGames.ProjectHolo.Managers;


namespace EmptyHouseGames.ProjectHolo.Network
{
    struct FSerializableData
    {
        public ISerializable Serializable;
        // The simulation tick (see EHGameState.r_SimulationTick) during which this serializable was registered
        public int TickAdded;
    }

    /// <summary>
    /// This script will keep track of all objects that need to be serialized for rollback. This class is in our Networking Namespace because it is primarily used in the case of online multiplayer.
    ///
    /// Saved states are kept in a fixed size ring buffer indexed by simulation tick, so memory never grows and a saved
    /// state can be loaded any number of times (two late packets that point at the same frame both roll back correctly).
    /// Every save is labeled with two numbers:
    ///  - Frame: EHGameState.r_CurrentFrame. Resets every round. This is the number the network input code talks in.
    ///  - Tick: EHGameState.r_SimulationTick. Never resets during a match. Used to decide which objects were created
    ///          after the save and must be removed when we roll back to it.
    /// </summary>
    public class EHGameSerializationManager : EHBaseGameManager
    {
        // How many frames into the past we are able to roll back. Anything older than this is assumed to be confirmed.
        public const int MaxRollbackFrames = 32;

        private struct FSavedGameState
        {
            public bool IsValid;
            public int Frame;
            public int Tick;
            public EHStateHolder[] StateHolders;
        }

        private readonly List<FSerializableData> SerializedObjectList = new List<FSerializableData>();
        private readonly FSavedGameState[] SavedStates = new FSavedGameState[MaxRollbackFrames];

        /// <summary>
        /// Initializes our Game Serialization Manager. Note that it will do a search for all monobehaviour objects in the scene. So you will need to manually add
        /// all other non monobehaviour objects here. An Example of this will be the gamestate that needs to be added to our serialization manger.
        /// </summary>
        public override void Initialize()
        {
            base.Initialize();
        }

        /// <summary>
        /// Saves the state of every registered serializable. Call this right before simulating a frame, so the save
        /// labeled frame F holds the state the game was in before frame F was processed.
        /// </summary>
        public void SaveGameState()
        {
            EHGameState GameState = EHGameInstance.Instance.GameState;
            int Tick = GameState.r_SimulationTick;
            EHStateHolder[] StateHolders = new EHStateHolder[SerializedObjectList.Count];
            for (int i = 0; i < StateHolders.Length; ++i)
            {
                EHStateHolder StateHolder = SerializedObjectList[i].Serializable.SaveStateHolder();
                if (StateHolder != null)
                {
                    StateHolders[i] = (EHStateHolder)StateHolder.Clone();
                }
                else
                {
                    Debug.LogError("State Was NULL...This shouldn't happen: " + i);
                }
            }

            SavedStates[EHMath.Mod(Tick, MaxRollbackFrames)] = new FSavedGameState()
            {
                IsValid = true,
                Frame = GameState.r_CurrentFrame,
                Tick = Tick,
                StateHolders = StateHolders,
            };
        }

        /// <summary>
        /// Returns true if we have a saved state for the frame passed in (in round frames, EHGameState.r_CurrentFrame)
        /// </summary>
        public bool HasSavedStateAtFrame(int Frame) => FindSavedStateIndex(Frame) >= 0;

        /// <summary>
        /// Debug helper. The saved state for a frame, to compare against. Do not modify it.
        /// </summary>
        public EHStateHolder[] PeekSavedStateAtFrame(int Frame)
        {
            int SaveIndex = FindSavedStateIndex(Frame);
            return SaveIndex >= 0 ? SavedStates[SaveIndex].StateHolders : null;
        }

        /// <summary>
        /// Restores the game to the state it was in before the given frame was simulated. The saved state is NOT
        /// consumed; it can be loaded again. Serializables that were registered after the save are unregistered and
        /// any saves that came after it are invalidated, since they belong to a timeline that no longer exists.
        ///
        /// NOTE: this only restores state. Objects that were created after the save still exist in the scene;
        /// the game mode is responsible for destroying them (see EHLocalGameMode.RemoveObjectsCreatedAfterTick)
        /// </summary>
        /// <param name="Frame">The round frame to restore</param>
        /// <param name="SavedTick">The simulation tick of the save that was loaded</param>
        /// <returns>False if no save exists for that frame (it is too old or was never saved)</returns>
        public bool LoadGameStateAtFrame(int Frame, out int SavedTick)
        {
            SavedTick = -1;
            int SaveIndex = FindSavedStateIndex(Frame);
            if (SaveIndex < 0)
            {
                return false;
            }

            FSavedGameState SavedState = SavedStates[SaveIndex];
            SavedTick = SavedState.Tick;
            RemoveSerializablesAddedAfterTick(SavedTick);

            if (SerializedObjectList.Count != SavedState.StateHolders.Length)
            {
                Debug.LogError($"Serializable count {SerializedObjectList.Count} does not match the saved state count " +
                               $"{SavedState.StateHolders.Length} at frame {Frame}. An object was likely registered outside of a game tick.");
            }

            for (int i = 0; i < SerializedObjectList.Count; ++i)
            {
                EHStateHolder StateToLoad = null;
                if (i < SavedState.StateHolders.Length && SavedState.StateHolders[i] != null)
                {
                    // Hand out a copy so that the live game never writes into our saved state. Otherwise loading the
                    // same save a second time would give us whatever the game had changed it to.
                    StateToLoad = (EHStateHolder)SavedState.StateHolders[i].Clone();
                }
                SerializedObjectList[i].Serializable.LoadStateHolder(StateToLoad);
            }

            foreach (FSerializableData SerializableData in SerializedObjectList)
            {
                if (SerializableData.Serializable is IPostLoadSerializable PostLoad)
                {
                    PostLoad.OnAllStatesLoaded();
                }
            }

            InvalidateSavesAfterTick(SavedTick);
            return true;
        }

        /// <summary>
        /// Throws away every saved state. Call this when frame numbers restart (a new round begins)
        /// </summary>
        public void ClearAllSavedStates()
        {
            for (int i = 0; i < SavedStates.Length; ++i)
            {
                SavedStates[i] = default;
            }
        }

        public void AddSerializable(int Tick, ISerializable Serializable)
        {
            if (Serializable != null)
            {
                SerializedObjectList.Add(new FSerializableData()
                {
                    TickAdded = Tick,
                    Serializable = Serializable
                });
            }
        }

        private void RemoveSerializablesAddedAfterTick(int Tick)
        {
            // Serializables are always added in tick order, so we can stop at the first one that is old enough
            for (int i = SerializedObjectList.Count - 1; i >= 0; --i)
            {
                if (SerializedObjectList[i].TickAdded <= Tick)
                {
                    return;
                }
                SerializedObjectList.RemoveAt(i);
            }
        }

        private void InvalidateSavesAfterTick(int Tick)
        {
            for (int i = 0; i < SavedStates.Length; ++i)
            {
                if (SavedStates[i].IsValid && SavedStates[i].Tick > Tick)
                {
                    SavedStates[i] = default;
                }
            }
        }

        private int FindSavedStateIndex(int Frame)
        {
            int BestIndex = -1;
            for (int i = 0; i < SavedStates.Length; ++i)
            {
                if (!SavedStates[i].IsValid || SavedStates[i].Frame != Frame) continue;
                // Frames do not advance outside of InMatch, so in theory more than one save can share a frame number.
                // The most recent one is the one that belongs to the current timeline.
                if (BestIndex < 0 || SavedStates[i].Tick > SavedStates[BestIndex].Tick)
                {
                    BestIndex = i;
                }
            }
            return BestIndex;
        }

        public int DebugSerializedObjectCount() => SerializedObjectList.Count;

        /// <summary>
        /// Debug helper. Returns a copy of the current state of every registered serializable, without saving it
        /// </summary>
        public EHStateHolder[] CaptureCurrentState()
        {
            EHStateHolder[] StateHolders = new EHStateHolder[SerializedObjectList.Count];
            for (int i = 0; i < StateHolders.Length; ++i)
            {
                EHStateHolder StateHolder = SerializedObjectList[i].Serializable.SaveStateHolder();
                StateHolders[i] = (EHStateHolder)StateHolder?.Clone();
            }
            return StateHolders;
        }

        /// <summary>
        /// Debug helper. True if the rollback test should not report differences in this serializable (UI)
        /// </summary>
        public bool IsIgnoredByRollbackTest(int Index)
        {
            return Index >= 0 && Index < SerializedObjectList.Count &&
                   SerializedObjectList[Index].Serializable is IRollbackTestIgnored;
        }

        /// <summary>
        /// Debug helper. A readable name for the serializable at this index, e.g. "GuraCharacter (EHMovementComponent)"
        /// </summary>
        public string DescribeSerializable(int Index)
        {
            if (Index < 0 || Index >= SerializedObjectList.Count) return $"<index {Index} out of range>";
            ISerializable Serializable = SerializedObjectList[Index].Serializable;
            if (Serializable is UnityEngine.Object UnityObject && UnityObject != null)
            {
                return $"{UnityObject.name} ({Serializable.GetType().Name})";
            }
            return Serializable?.GetType().Name ?? "<null>";
        }
    }
}

/// <summary>
/// Our base state holder class. Primitive members are safe to store in our state holder, but be very careful about how you
/// approach storing object references. References that may not exist and need to be restored or instantiated objects that
/// may be changed over the course of the game before rollback can take place may effect the outcome of our player rollback
///
/// NOTE: Clone is a shallow copy. Any List/Dictionary/array stored in a state holder must either be copied by the
/// owning component in both SaveStateHolder AND LoadStateHolder, or be copied in an override of CopyCollections.
/// Otherwise the live game and the saved state will share it, and the live game will change the save.
/// </summary>
public class EHStateHolder : ICloneable
{
    public int FrameCreated;

    public object Clone()
    {
        EHStateHolder ClonedState = (EHStateHolder)this.MemberwiseClone();
        ClonedState.CopyCollections();
        return ClonedState;
    }

    /// <summary>
    /// Called on the new copy after Clone. Override this to replace arrays/lists with copies of themselves.
    /// </summary>
    protected virtual void CopyCollections() { }
}
