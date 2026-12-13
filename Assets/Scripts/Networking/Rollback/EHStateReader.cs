using System;
using System.Collections.Generic;
using UnityEngine;
using Unity.IL2CPP.CompilerServices;

namespace EmptyHouseGames.ProjectHolo.Network
{
    /// <summary>
    /// Turns a SimId back into the registered serializable. Implemented by EHGameSerializationManager.
    /// </summary>
    public interface IEHSimIdResolver
    {
        /// <summary>
        /// The serializable registered with this SimId, or null if there is none
        /// </summary>
        ISerializable ResolveSimId(int SimId);
    }

    /// <summary>
    /// Reads state written by EHStateWriter, in the same order it was written. One reader is reused for every load,
    /// so reading allocates nothing. Values are read straight into the live objects: collections are cleared and
    /// refilled, fixed-size arrays are overwritten in place. Never replace a live collection with a new one.
    /// </summary>
    // IL2CPP: no per-element array bounds checks in this class. Every access is range-checked explicitly first
    // (Take checks the remaining length; arrays filled in place are checked against their length), so the generated checks would only slow the byte copies down. Mono (the editor) keeps its checks.
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    public sealed class EHStateReader
    {
        private const int MaxObjectDepth = 8;

        private byte[] Buffer;
        private int Length;
        public int Position { get; private set; }
        private IEHSimIdResolver Resolver;

        /// <summary>
        /// Where ReadEvent and ReadAsset find references: the LocalReferences of the snapshot being read
        /// </summary>
        public List<object> LocalReferences;

        private readonly int[] ObjectStarts = new int[MaxObjectDepth];
        private readonly int[] ObjectEnds = new int[MaxObjectDepth];
        // A string or a Type. Types are only turned into a name when an error is reported (Type.Name can allocate)
        private readonly object[] ObjectNames = new object[MaxObjectDepth];
        private int ObjectDepth;

        /// <summary>
        /// Start reading the first Length bytes of SourceBuffer. References are resolved through SimIdResolver.
        /// </summary>
        public void Begin(byte[] SourceBuffer, int SourceLength, IEHSimIdResolver SimIdResolver)
        {
            Buffer = SourceBuffer;
            Length = SourceLength;
            Position = 0;
            Resolver = SimIdResolver;
            ObjectDepth = 0;
        }

        public bool IsAtEnd => Position >= Length;

        /// <summary>
        /// Continue reading from NewPosition (for example the start of one serializable, from EHStateSnapshot.Offsets)
        /// </summary>
        public void Seek(int NewPosition)
        {
            if (NewPosition < 0 || NewPosition > Length)
            {
                throw new ArgumentOutOfRangeException(nameof(NewPosition), $"EHStateReader: can't seek to {NewPosition}, the save is {Length} bytes");
            }
            Position = NewPosition;
        }

        #region objects
        /// <summary>
        /// Matches EHStateWriter.BeginObject. In the editor and development builds this checks the type id written by
        /// the save, and EndObject checks that ReadState read exactly as many bytes as WriteState wrote. If it did not,
        /// the error names the object and the reader skips to the end of that object, so the objects after it still
        /// load correctly.
        /// </summary>
        /// <param name="TypeId">Must equal the TypeId passed to BeginObject when writing</param>
        /// <param name="DebugName">Used in error messages only</param>
        public void BeginObject(int TypeId, string DebugName) => BeginObjectInternal(TypeId, DebugName);

        /// <summary>
        /// Same as BeginObject(int, string), naming the object by its type without allocating a string
        /// </summary>
        public void BeginObject(int TypeId, Type DebugType) => BeginObjectInternal(TypeId, DebugType);

        private static string NameOf(object DebugName) => DebugName is Type DebugType ? DebugType.Name : DebugName as string;

        private void BeginObjectInternal(int TypeId, object DebugName)
        {
            if (!EHRollbackSettings.GuardsEnabled) return;
            if (ObjectDepth >= MaxObjectDepth)
            {
                Debug.LogError($"EHStateReader: objects nested deeper than {MaxObjectDepth}");
                return;
            }
            int SavedTypeId = ReadInt();
            int ObjectLength = ReadInt();
            if (SavedTypeId != TypeId)
            {
                Debug.LogError($"EHStateReader: expected state of {NameOf(DebugName)} but the save holds a different type " +
                               $"(type id {SavedTypeId}, expected {TypeId}). The serializable list does not match the save.");
            }
            ObjectStarts[ObjectDepth] = Position;
            ObjectEnds[ObjectDepth] = Position + ObjectLength;
            ObjectNames[ObjectDepth] = DebugName;
            ++ObjectDepth;
        }

        public void EndObject()
        {
            if (!EHRollbackSettings.GuardsEnabled || ObjectDepth == 0) return;
            --ObjectDepth;
            int ExpectedEnd = ObjectEnds[ObjectDepth];
            if (Position != ExpectedEnd)
            {
                int Start = ObjectStarts[ObjectDepth];
                Debug.LogError($"EHStateReader: {NameOf(ObjectNames[ObjectDepth])} read {Position - Start} bytes but wrote " +
                               $"{ExpectedEnd - Start}. WriteState and ReadState must write and read the same values " +
                               "in the same order.");
                Position = ExpectedEnd;
            }
        }
        #endregion objects

        #region primitives
        // Bytes are read straight from the array with shifts (see EHStateWriter for why not Span/BinaryPrimitives)
        public int ReadInt() => GetInt32(Buffer, Take(4));
        public uint ReadUInt() => unchecked((uint)GetInt32(Buffer, Take(4)));
        public short ReadShort()
        {
            int At = Take(2);
            return (short)(Buffer[At] | (Buffer[At + 1] << 8));
        }
        public ushort ReadUShort()
        {
            int At = Take(2);
            return (ushort)(Buffer[At] | (Buffer[At + 1] << 8));
        }
        public ulong ReadULong()
        {
            int At = Take(8);
            ulong Low = unchecked((uint)GetInt32(Buffer, At));
            ulong High = unchecked((uint)GetInt32(Buffer, At + 4));
            return Low | (High << 32);
        }
        public long ReadLong() => unchecked((long)ReadULong());
        public byte ReadByte() => Buffer[Take(1)];
        public bool ReadBool() => Buffer[Take(1)] != 0;
        public float ReadFloat() => BitConverter.Int32BitsToSingle(ReadInt());
        #endregion primitives

        #region game types
        public FVector2 ReadVector2()
        {
            float X = ReadFloat();
            float Y = ReadFloat();
            return new FVector2(X, Y);
        }

        public FVector2Int ReadVector2Int()
        {
            int X = ReadInt();
            int Y = ReadInt();
            return new FVector2Int(X, Y);
        }

        public FRect2D ReadRect()
        {
            FVector2 RectPosition = ReadVector2();
            FVector2 RectSize = ReadVector2();
            return new FRect2D() { RectPosition = RectPosition, RectSize = RectSize };
        }

        public Color ReadColor()
        {
            float R = ReadFloat();
            float G = ReadFloat();
            float B = ReadFloat();
            float A = ReadFloat();
            return new Color(R, G, B, A);
        }
        #endregion game types

        #region references and collections
        /// <summary>
        /// Reads a reference written by EHStateWriter.WriteRef
        /// </summary>
        public T ReadRef<T>() where T : class
        {
            int SimId = ReadInt();
            if (SimId < 0) return null;
            ISerializable Serializable = Resolver?.ResolveSimId(SimId);
            T Result = Serializable as T;
            if (Result == null)
            {
                Debug.LogError(Serializable == null
                    ? $"EHStateReader: no serializable is registered with SimId {SimId} (expected {typeof(T).Name})"
                    : $"EHStateReader: SimId {SimId} is a {Serializable.GetType().Name}, expected {typeof(T).Name}");
            }
            return Result;
        }

        /// <summary>
        /// Reads a delegate saved by EHStateWriter.WriteEvent
        /// </summary>
        public T ReadEvent<T>() where T : Delegate => ReadLocalReference<T>();

        /// <summary>
        /// Reads an asset reference saved by EHStateWriter.WriteAsset
        /// </summary>
        public T ReadAsset<T>() where T : UnityEngine.Object => ReadLocalReference<T>();

        private T ReadLocalReference<T>() where T : class
        {
            int Index = ReadInt();
            return LocalReferences != null && Index >= 0 && Index < LocalReferences.Count ? LocalReferences[Index] as T : null;
        }

        public int ReadCount()
        {
            int Count = ReadInt();
            // Every item is at least one byte, so a count bigger than what is left can only be a broken save
            if (Count < 0 || Count > Length - Position)
            {
                throw new InvalidOperationException($"EHStateReader: invalid collection count {Count}. The save is corrupt " +
                                                    "or WriteState/ReadState are out of order.");
            }
            return Count;
        }

        /// <summary>
        /// Reads a list written by EHStateWriter.WriteRefList into an existing list: clears it, then adds each item
        /// </summary>
        public void ReadRefListInto<T>(List<T> Target) where T : class
        {
            int Count = ReadCount();
            Target.Clear();
            for (int i = 0; i < Count; ++i)
            {
                Target.Add(ReadRef<T>());
            }
        }

        /// <summary>
        /// Reads an array written by EHStateWriter.WriteRefArray into an existing array of the same length. The array
        /// is never replaced. If the lengths differ the extra items are skipped/cleared and an error is logged.
        /// </summary>
        public void ReadRefArrayInPlace<T>(T[] Target) where T : class
        {
            int Count = ReadCount();
            int TargetLength = Target?.Length ?? 0;
            if (Count != TargetLength)
            {
                Debug.LogError($"EHStateReader: saved array of {typeof(T).Name} has {Count} items but the live array " +
                               $"has {TargetLength}. Fixed-size arrays must keep their size for the whole match.");
            }
            for (int i = 0; i < Count; ++i)
            {
                T Value = ReadRef<T>();
                if (i < TargetLength) Target[i] = Value;
            }
            for (int i = Count; i < TargetLength; ++i)
            {
                Target[i] = null;
            }
        }

        /// <summary>
        /// Reads an array written by EHStateWriter.Write(int[]) into an existing array of the same length
        /// </summary>
        public void ReadArrayInPlace(int[] Target)
        {
            int Count = ReadCount();
            int TargetLength = Target?.Length ?? 0;
            if (Count != TargetLength)
            {
                Debug.LogError($"EHStateReader: saved int array has {Count} items but the live array has {TargetLength}. " +
                               "Fixed-size arrays must keep their size for the whole match.");
            }
            for (int i = 0; i < Count; ++i)
            {
                int Value = ReadInt();
                if (i < TargetLength) Target[i] = Value;
            }
        }

        /// <summary>
        /// Reads a list written by EHStateWriter.Write(List&lt;int&gt;): clears it, then adds each item
        /// </summary>
        public void ReadListInto(List<int> Target)
        {
            int Count = ReadCount();
            Target.Clear();
            for (int i = 0; i < Count; ++i)
            {
                Target.Add(ReadInt());
            }
        }
        #endregion references and collections

        /// <summary>
        /// Checks ByteCount bytes are left, moves past them and returns where they start
        /// </summary>
        private int Take(int ByteCount)
        {
            if (Position + ByteCount > Length)
            {
                throw new InvalidOperationException($"EHStateReader: tried to read past the end of the save " +
                                                    $"({Position + ByteCount} > {Length}). WriteState/ReadState are out of order.");
            }
            int Start = Position;
            Position += ByteCount;
            return Start;
        }

        private static int GetInt32(byte[] Source, int At)
        {
            return Source[At] | (Source[At + 1] << 8) | (Source[At + 2] << 16) | (Source[At + 3] << 24);
        }
    }
}
