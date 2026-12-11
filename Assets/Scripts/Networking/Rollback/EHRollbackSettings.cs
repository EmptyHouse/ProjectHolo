using System;
using System.Collections.Generic;

namespace EmptyHouseGames.ProjectHolo.Network
{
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
