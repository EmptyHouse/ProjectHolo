using System;
using System.Collections.Generic;

namespace ProjectHolo.AIBehaviour
{

    public readonly struct FBlackboardKey : IEquatable<FBlackboardKey>
    {
        private readonly string name;
        private readonly int hashKey;

        public FBlackboardKey(string name)
        {
            this.name = name;
            hashKey = name.GetHashCode();
        }
        
        public bool Equals(FBlackboardKey Other)
        {
            return hashKey == Other.hashKey;
        }

        public override bool Equals(object obj)
        {
            if (obj is FBlackboardKey Other)
            {
                return Equals(Other);
            }

            return false;
        }

        public override int GetHashCode() => hashKey;
        public override string ToString() => name;

        public static bool operator ==(FBlackboardKey lhs, FBlackboardKey rhs) => lhs.hashKey == rhs.hashKey;
        public static bool operator !=(FBlackboardKey lhs, FBlackboardKey rhs) => lhs.hashKey != rhs.hashKey;
    }

    public readonly struct FBlackboardEntry<T>
    {
        public FBlackboardKey Key { get; }
        public T Value { get; }
        public Type ValueType { get; }

        public FBlackboardEntry(FBlackboardKey Key, T Value)
        {
            this.Key = Key;
            this.Value = Value;
            ValueType = typeof(T);
        }

        public override bool Equals(object obj) => obj is FBlackboardEntry<T> other && other.Key == Key;
        public override int GetHashCode() => Key.GetHashCode();
    }
    
    public class EHBlackboard
    {
        private readonly Dictionary<FBlackboardKey, object> Variables = new Dictionary<FBlackboardKey, object>();

        public bool TryGetVariable<T>(FBlackboardKey Key, out T Value)
        {
            if (Variables.TryGetValue(Key, out object outValue) && outValue is FBlackboardEntry<T> CastedEntry)
            {
                Value = CastedEntry.Value;
                return true;
            }

            Value = default;
            return false;
        }

        public void SetVariable<T>(FBlackboardKey Key, T Value)
        {
            Variables[Key] = new FBlackboardEntry<T>(Key, Value);
        }

        public T GetVariable<T>(FBlackboardKey Key, T DefaultValue = default)
        {
            return TryGetVariable(Key, out T Value) ? Value : DefaultValue;
        }

        public void Clear() => Variables.Clear();
    }
}