using System.Collections.Generic;
using UnityEngine;
using System;
using Unity.Profiling;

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
    public class EHGameSerializationManager : EHBaseGameManager, IEHSimIdResolver
    {
        // How many frames into the past we are able to roll back. Anything older than this is assumed to be confirmed.
        public const int MaxRollbackFrames = 32;

        private struct FSavedGameState
        {
            public bool IsValid;
            public int Frame;
            public int Tick;
            // Owned by the slot and reused by every save into it
            public EHStateSnapshot Snapshot;
        }

        // Shown in the Unity Profiler (CPU Usage, and the GC Alloc column in Hierarchy view). Use these to measure
        // what saving and loading cost per frame.
        private static readonly ProfilerMarker SaveMarker = new ProfilerMarker("Rollback.Save");
        private static readonly ProfilerMarker LoadMarker = new ProfilerMarker("Rollback.Load");

        private readonly List<FSerializableData> SerializedObjectList = new List<FSerializableData>();
        private readonly FSavedGameState[] SavedStates = new FSavedGameState[MaxRollbackFrames];
        private readonly EHStateWriter StateWriter = new EHStateWriter();
        private readonly EHStateReader StateReader = new EHStateReader();

        /// <summary>
        /// Debug: per-type save/load cost, logged every few hundred saves while IsEnabled. See EHRollbackCostReport.
        /// </summary>
        public readonly EHRollbackCostReport CostReport = new EHRollbackCostReport();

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
            SaveGameState(GameState.r_CurrentFrame, GameState.r_SimulationTick);
        }

        /// <summary>
        /// Same as SaveGameState(), with the frame and tick passed in. Used by tests that have no EHGameInstance.
        /// </summary>
        public void SaveGameState(int Frame, int Tick)
        {
            using ProfilerMarker.AutoScope MarkerScope = SaveMarker.Auto();
            ref FSavedGameState Slot = ref SavedStates[EHMath.Mod(Tick, MaxRollbackFrames)];
            Slot.Snapshot ??= new EHStateSnapshot();
            WriteSnapshot(Slot.Snapshot, CostReport.IsEnabled);
            Slot.IsValid = true;
            Slot.Frame = Frame;
            Slot.Tick = Tick;
        }

        /// <summary>
        /// Writes the current state of every registered serializable into Snapshot
        /// </summary>
        private void WriteSnapshot(EHStateSnapshot Snapshot, bool MeasureCost)
        {
            int Count = SerializedObjectList.Count;
            Snapshot.Prepare(Count);
            StateWriter.FieldLog = Snapshot.Fields;
            StateWriter.LocalReferences = Snapshot.LocalReferences;
            StateWriter.Begin(Snapshot.Bytes);
            for (int i = 0; i < Count; ++i)
            {
                ISerializable Serializable = SerializedObjectList[i].Serializable;
                if (MeasureCost) CostReport.BeginObject();
                Snapshot.Offsets[i] = StateWriter.Position;
                StateWriter.BeginObject(EHRollbackSettings.GetTypeId(Serializable.GetType()));
                Serializable.WriteState(StateWriter);
                StateWriter.EndObject();
                Snapshot.Ends[i] = StateWriter.Position;
                if (MeasureCost) CostReport.EndObject(Serializable.GetType(), false);
            }
            // The writer may have replaced the buffer with a bigger one
            Snapshot.Bytes = StateWriter.Buffer;
            Snapshot.Length = StateWriter.Position;
            Snapshot.Checksum = EHStateHash.Compute(Snapshot.Bytes, Snapshot.Length);
            StateWriter.FieldLog = null;
            StateWriter.LocalReferences = null;
            if (MeasureCost) CostReport.EndSave();
        }

        /// <summary>
        /// Returns true if we have a saved state for the frame passed in (in round frames, EHGameState.r_CurrentFrame)
        /// </summary>
        public bool HasSavedStateAtFrame(int Frame) => FindSavedStateIndex(Frame) >= 0;

        /// <summary>
        /// Debug helper. The saved state for a frame, to compare against. Do not modify it, and do not keep it: the
        /// slot is reused, so the next save into it overwrites it. Use EHStateSnapshot.CloneForDebug to keep a copy.
        /// </summary>
        public EHStateSnapshot PeekSavedStateAtFrame(int Frame)
        {
            int SaveIndex = FindSavedStateIndex(Frame);
            return SaveIndex >= 0 ? SavedStates[SaveIndex].Snapshot : null;
        }

        /// <summary>
        /// Checksum of the state saved for a frame.
        /// Returns false if there is no save for that frame.
        /// </summary>
        public bool TryGetSavedChecksum(int Frame, out ulong Checksum)
        {
            int SaveIndex = FindSavedStateIndex(Frame);
            Checksum = SaveIndex >= 0 ? SavedStates[SaveIndex].Snapshot.Checksum : 0;
            return SaveIndex >= 0;
        }

        /// <summary>
        /// Fingerprint of the state saved for a frame, to compare with the other player's in an online match.
        /// UI is left out (IRollbackTestIgnored), and so are what events and asset fields point to, which are only
        /// meaningful on this machine.
        /// </summary>
        /// <param name="Total">Changes if any object differs</param>
        /// <param name="ObjectHashes">A short hash of each object, by SimId, to tell which ones differ. 0 for UI</param>
        /// <returns>False if there is no save for that frame</returns>
        public bool TryGetSavedFingerprint(int Frame, out ulong Total, out ushort[] ObjectHashes)
        {
            Total = 0;
            ObjectHashes = null;
            int SaveIndex = FindSavedStateIndex(Frame);
            if (SaveIndex < 0) return false;

            EHStateSnapshot Snapshot = SavedStates[SaveIndex].Snapshot;
            ObjectHashes = new ushort[Snapshot.Count];
            for (int i = 0; i < Snapshot.Count; ++i)
            {
                if (IsIgnoredByRollbackTest(i)) continue;
                ulong ObjectHash = Snapshot.ObjectChecksum(i);
                ObjectHashes[i] = (ushort)ObjectHash;
                Total = (Total ^ ObjectHash) * 1099511628211UL;
            }
            return true;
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
        /// <summary>
        /// True while LoadGameStateAtFrame restores objects. Loading turns GameObjects on and off (actors, animated
        /// hitboxes), which runs Unity's OnEnable/OnDisable: gameplay reactions to those must not run then, or they
        /// change state that was just restored, depending on the order objects happen to load in
        /// </summary>
        public static bool IsLoadingState { get; private set; }

        public bool LoadGameStateAtFrame(int Frame, out int SavedTick)
        {
            using ProfilerMarker.AutoScope MarkerScope = LoadMarker.Auto();
            SavedTick = -1;
            int SaveIndex = FindSavedStateIndex(Frame);
            if (SaveIndex < 0)
            {
                return false;
            }

            FSavedGameState SavedState = SavedStates[SaveIndex];
            EHStateSnapshot Snapshot = SavedState.Snapshot;
            SavedTick = SavedState.Tick;
            RemoveSerializablesAddedAfterTick(SavedTick);

            if (SerializedObjectList.Count != Snapshot.Count)
            {
                Debug.LogError($"Serializable count {SerializedObjectList.Count} does not match the saved state count " +
                               $"{Snapshot.Count} at frame {Frame}. An object was likely registered outside of a game tick.");
            }

            StateReader.Begin(Snapshot.Bytes, Snapshot.Length, this);
            StateReader.LocalReferences = Snapshot.LocalReferences;
            bool MeasureCost = CostReport.IsEnabled;
            IsLoadingState = true;
            try
            {
                for (int i = 0; i < SerializedObjectList.Count; ++i)
                {
                    ISerializable Serializable = SerializedObjectList[i].Serializable;
                    if (MeasureCost) CostReport.BeginObject();
                    if (i < Snapshot.Count)
                    {
                        // Seek to the object instead of trusting the read position, so one broken object can't shift the rest
                        StateReader.Seek(Snapshot.Offsets[i]);
                        StateReader.BeginObject(EHRollbackSettings.GetTypeId(Serializable.GetType()), Serializable.GetType());
                        Serializable.ReadState(StateReader);
                        StateReader.EndObject();
                    }
                    if (MeasureCost) CostReport.EndObject(Serializable.GetType(), true);
                }
                if (MeasureCost) CostReport.EndLoad();

                foreach (FSerializableData SerializableData in SerializedObjectList)
                {
                    if (SerializableData.Serializable is IPostLoadSerializable PostLoad)
                    {
                        PostLoad.OnAllStatesLoaded();
                    }
                }
            }
            finally
            {
                IsLoadingState = false;
            }

            InvalidateSavesAfterTick(SavedTick);
            return true;
        }

        /// <summary>
        /// Throws away every saved state. Call this when frame numbers restart (a new round begins)
        /// </summary>
        public void ClearAllSavedStates()
        {
            // Keep each slot's snapshot so its buffers are reused
            for (int i = 0; i < SavedStates.Length; ++i)
            {
                SavedStates[i].IsValid = false;
            }
        }

        public void AddSerializable(int Tick, ISerializable Serializable)
        {
            if (Serializable != null)
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                int OldSimId = Serializable.SimId;
                if (OldSimId >= 0 && OldSimId < SerializedObjectList.Count &&
                    ReferenceEquals(SerializedObjectList[OldSimId].Serializable, Serializable))
                {
                    Debug.LogWarning($"[Rollback] {DescribeSerializable(OldSimId)} was registered twice. It will be saved " +
                                     "twice and saved references to it will use the newer id.");
                }
#endif
                Serializable.SimId = SerializedObjectList.Count;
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
                SerializedObjectList[i].Serializable.SimId = -1;
                SerializedObjectList.RemoveAt(i);
            }
        }

        /// <summary>
        /// The serializable registered with this SimId (its index in the registration list), or null
        /// </summary>
        public ISerializable ResolveSimId(int SimId)
        {
            return SimId >= 0 && SimId < SerializedObjectList.Count ? SerializedObjectList[SimId].Serializable : null;
        }

        private void InvalidateSavesAfterTick(int Tick)
        {
            for (int i = 0; i < SavedStates.Length; ++i)
            {
                if (SavedStates[i].IsValid && SavedStates[i].Tick > Tick)
                {
                    SavedStates[i].IsValid = false;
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
        /// Debug helper. Returns a copy of the current state of every registered serializable, without saving it.
        /// Allocates a new snapshot.
        /// </summary>
        public EHStateSnapshot CaptureCurrentState()
        {
            EHStateSnapshot Snapshot = new EHStateSnapshot();
            WriteSnapshot(Snapshot, false);
            return Snapshot;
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
