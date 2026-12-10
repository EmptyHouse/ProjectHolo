using System;
using System.Collections.Generic;

namespace EmptyHouseGames.ProjectHolo.Network
{
    /// <summary>
    /// Implement on an ISerializable to save its rollback state as bytes instead of an EHStateHolder clone.
    /// See Docs/RollbackStateSaving.md. While the migration is in progress the serialization manager supports both:
    /// a serializable that implements IRollbackState is saved with WriteState/ReadState, any other one still uses
    /// SaveStateHolder/LoadStateHolder.
    ///
    /// ReadState writes straight into the live object. It runs for every object before any IPostLoadSerializable
    /// OnAllStatesLoaded, so values that depend on other objects (transforms, visuals, re-evaluating the Animator)
    /// belong in OnAllStatesLoaded.
    /// </summary>
    public interface IRollbackState
    {
        /// <summary>
        /// Migration only (remove once every serializable is binary). False makes the manager save this object
        /// through SaveStateHolder/LoadStateHolder instead. Leaf components return true. A base class returns true only
        /// when the object's most-derived state has a WriteState/ReadState, so a subclass that adds state and is
        /// not migrated yet keeps using its holder (see EHSceneComponent.UsesBinaryState).
        /// </summary>
        bool UsesBinaryState { get; }

        void WriteState(EHStateWriter Writer);
        void ReadState(EHStateReader Reader);
    }

    public static class EHRollbackSettings
    {
        /// <summary>
        /// True in the editor and development builds: every object's state is wrapped in a type id + length so a
        /// WriteState/ReadState mismatch is reported by name. Saves are only read by the build that wrote them, but
        /// checksums from a development build and a release build will not match each other.
        /// </summary>
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public static readonly bool GuardsEnabled = true;
#else
        public static readonly bool GuardsEnabled = false;
#endif

        private static readonly Dictionary<Type, int> TypeIds = new Dictionary<Type, int>();

        /// <summary>
        /// Stable id of a type, for EHStateWriter.BeginObject / EHStateReader.BeginObject. Same in every run.
        /// </summary>
        public static int GetTypeId(Type ObjectType)
        {
            if (!TypeIds.TryGetValue(ObjectType, out int TypeId))
            {
                TypeId = EHStateHash.HashString(ObjectType.FullName);
                TypeIds[ObjectType] = TypeId;
            }
            return TypeId;
        }
    }
}
