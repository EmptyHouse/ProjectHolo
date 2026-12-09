using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace EmptyHouseGames.ProjectHolo.Network
{
    /// <summary>
    /// Builds a hash of a saved state (EHStateHolder) by walking its fields with reflection. Two states that hold the
    /// same values give the same hash, so it can be used to check that a rollback + replay ends in the same place as
    /// the original simulation (and later, to detect desyncs between two players).
    ///
    /// Rules:
    ///  - Numbers, bools, enums and strings are hashed by value. Floats are hashed by their exact bits.
    ///  - Structs and plain C# objects are hashed field by field.
    ///  - Unity objects (components, ScriptableObjects) are hashed by type and name, not by instance id, because
    ///    objects re-created during a replay get new instance ids.
    ///  - Lists and arrays are hashed in order. HashSets and Dictionaries ignore order.
    ///  - Delegates (UnityAction etc.) are skipped. They are not game state.
    /// This is a debugging tool. It uses reflection and allocates, so do not run it every frame in a shipping build.
    /// </summary>
    public static class EHStateChecksum
    {
        private const int MaxDepth = 8;
        private const BindingFlags FieldFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly Dictionary<Type, FieldInfo[]> CachedFields = new Dictionary<Type, FieldInfo[]>();
        private static readonly Dictionary<Type, ulong> CachedTypeHashes = new Dictionary<Type, ulong>();
        // Unity object name hashes by instance id. Reading .name goes through native code and allocates a string every
        // time, which made hashing slow. Objects that are renamed after their first hash keep their old hash, which is
        // fine for a debug tool: our gameplay objects are only renamed right after they are created.
        private static readonly Dictionary<int, ulong> CachedUnityObjectHashes = new Dictionary<int, ulong>();

        /// <summary>
        /// Hash of an entire state holder
        /// </summary>
        public static ulong Compute(EHStateHolder State)
        {
            return HashValue(State, 0, new HashSet<object>(ReferenceComparer.Instance));
        }

        /// <summary>
        /// Hash of each field of the state holder, by field name. Used to report which fields changed
        /// </summary>
        public static Dictionary<string, ulong> ComputePerField(EHStateHolder State)
        {
            Dictionary<string, ulong> FieldHashes = new Dictionary<string, ulong>();
            if (State == null) return FieldHashes;
            foreach (FieldInfo Field in GetFields(State.GetType()))
            {
                if (IsSkippedType(Field.FieldType)) continue;
                FieldHashes[Field.DeclaringType.Name + "." + Field.Name] =
                    HashValue(Field.GetValue(State), 1, new HashSet<object>(ReferenceComparer.Instance));
            }
            return FieldHashes;
        }

        private static ulong HashValue(object Value, int Depth, HashSet<object> Visited)
        {
            if (Value == null) return 0x9E3779B97F4A7C15UL;

            Type ValueType = Value.GetType();
            switch (Value)
            {
                case bool b: return b ? 1UL : 2UL;
                case float f: return Mix((ulong)BitConverter.SingleToInt32Bits(f));
                case double d: return Mix((ulong)BitConverter.DoubleToInt64Bits(d));
                case string s: return HashString(s);
                case ulong u: return Mix(u);
                case Enum e: return Mix(unchecked((ulong)Convert.ToInt64(e)));
                case Delegate _: return 0;
                case UnityEngine.Object UnityObj:
                    // Destroyed Unity objects compare equal to null
                    if (UnityObj == null) return 0x9E3779B97F4A7C15UL;
                    int InstanceId = UnityObj.GetInstanceID();
                    if (!CachedUnityObjectHashes.TryGetValue(InstanceId, out ulong ObjectHash))
                    {
                        ObjectHash = Combine(HashType(ValueType), HashString(UnityObj.name));
                        CachedUnityObjectHashes[InstanceId] = ObjectHash;
                    }
                    return ObjectHash;
            }

            if (ValueType.IsPrimitive)
            {
                // int, short, byte, char, long, etc. (ulong, float, double and bool are handled above)
                return Mix(unchecked((ulong)Convert.ToInt64(Value)));
            }

            if (Depth > MaxDepth) return 0;

            if (!ValueType.IsValueType)
            {
                if (!Visited.Add(Value)) return 0xC2B2AE3D27D4EB4FUL; // already hashed further up this object graph
            }

            ulong Hash = HashType(ValueType);

            if (Value is IDictionary Dictionary)
            {
                // Order independent
                ulong Sum = 0;
                foreach (DictionaryEntry Entry in Dictionary)
                {
                    Sum += Combine(HashValue(Entry.Key, Depth + 1, Visited), HashValue(Entry.Value, Depth + 1, Visited));
                }
                return Combine(Hash, Combine(Sum, (ulong)Dictionary.Count));
            }

            if (IsUnorderedSet(ValueType) && Value is IEnumerable UnorderedSet)
            {
                ulong Sum = 0;
                ulong Count = 0;
                foreach (object Element in UnorderedSet)
                {
                    Sum += HashValue(Element, Depth + 1, Visited);
                    ++Count;
                }
                return Combine(Hash, Combine(Sum, Count));
            }

            if (Value is IEnumerable Sequence)
            {
                ulong Count = 0;
                foreach (object Element in Sequence)
                {
                    Hash = Combine(Hash, HashValue(Element, Depth + 1, Visited));
                    ++Count;
                }
                return Combine(Hash, Count);
            }

            // Structs and plain classes (including our own collections such as EHQueue): hash every field
            foreach (FieldInfo Field in GetFields(ValueType))
            {
                if (IsSkippedType(Field.FieldType)) continue;
                Hash = Combine(Hash, HashValue(Field.GetValue(Value), Depth + 1, Visited));
            }
            return Hash;
        }

        private static bool IsSkippedType(Type FieldType) => typeof(Delegate).IsAssignableFrom(FieldType);

        private static bool IsUnorderedSet(Type ValueType)
        {
            if (!ValueType.IsGenericType) return false;
            Type Definition = ValueType.GetGenericTypeDefinition();
            return Definition == typeof(HashSet<>);
        }

        private static FieldInfo[] GetFields(Type ValueType)
        {
            if (CachedFields.TryGetValue(ValueType, out FieldInfo[] Fields)) return Fields;

            // GetFields does not return private fields of base classes, so walk up the hierarchy
            List<FieldInfo> FieldList = new List<FieldInfo>();
            for (Type Current = ValueType; Current != null && Current != typeof(object); Current = Current.BaseType)
            {
                foreach (FieldInfo Field in Current.GetFields(FieldFlags | BindingFlags.DeclaredOnly))
                {
                    FieldList.Add(Field);
                }
            }
            Fields = FieldList.ToArray();
            CachedFields[ValueType] = Fields;
            return Fields;
        }

        private static ulong HashType(Type ValueType)
        {
            if (!CachedTypeHashes.TryGetValue(ValueType, out ulong TypeHash))
            {
                TypeHash = HashString(ValueType.FullName);
                CachedTypeHashes[ValueType] = TypeHash;
            }
            return TypeHash;
        }

        private static ulong HashString(string Value)
        {
            // FNV-1a. string.GetHashCode is not stable between runs/machines
            ulong Hash = 14695981039346656037UL;
            foreach (char Character in Value)
            {
                Hash ^= Character;
                Hash *= 1099511628211UL;
            }
            return Hash;
        }

        private static ulong Mix(ulong Value)
        {
            // SplitMix64 finalizer
            Value += 0x9E3779B97F4A7C15UL;
            Value = (Value ^ (Value >> 30)) * 0xBF58476D1CE4E5B9UL;
            Value = (Value ^ (Value >> 27)) * 0x94D049BB133111EBUL;
            return Value ^ (Value >> 31);
        }

        private static ulong Combine(ulong Hash, ulong Value) => Mix(Hash ^ (Value + 0x9E3779B97F4A7C15UL + (Hash << 6) + (Hash >> 2)));

        private class ReferenceComparer : IEqualityComparer<object>
        {
            public static readonly ReferenceComparer Instance = new ReferenceComparer();
            public new bool Equals(object A, object B) => ReferenceEquals(A, B);
            public int GetHashCode(object Obj) => RuntimeHelpers.GetHashCode(Obj);
        }
    }
}
