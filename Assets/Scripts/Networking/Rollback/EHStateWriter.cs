using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using Unity.IL2CPP.CompilerServices;
using Debug = UnityEngine.Debug;

namespace EmptyHouseGames.ProjectHolo.Network
{
    /// <summary>
    /// Writes rollback state into a byte buffer. One writer is reused for every save, so writing allocates nothing
    /// (the buffer only grows, by doubling, the first few times a save is bigger than any save before it).
    ///
    /// Rules for code that writes state (IRollbackState.WriteState):
    ///  - ReadState must read the exact same values in the exact same order.
    ///  - Enums: cast to int (or byte) when writing and back when reading. This avoids boxing.
    ///  - References to other simulation objects: WriteRef / WriteRefList / WriteRefArray. They are written as SimIds.
    ///  - Delegates that are subscribed or unsubscribed during a match: WriteEvent. Don't save the other delegates.
    ///  - Unity assets that change during a match: WriteAsset.
    ///  - Never write anything that is only a cache set at Initialize/Awake.
    ///  - The optional Name argument is only used in the editor, to report which field differs in the rollback test.
    ///    Pass a string literal (nameof(Field) or "Field") so it costs nothing.
    /// All values are written little endian. Floats are written by their exact bits.
    /// Bytes are written straight into the array with shifts: Span/BinaryPrimitives are several times slower on
    /// Unity's Mono (the editor), and no faster under IL2CPP.
    /// </summary>
    // IL2CPP: no per-element array bounds checks in this class. Every access is range-checked explicitly first
    // (Reserve grows the buffer before any write; the object stack is limited by MaxObjectDepth), so the generated checks would only slow the byte copies down. Mono (the editor) keeps its checks.
    [Il2CppSetOption(Option.ArrayBoundsChecks, false)]
    public sealed class EHStateWriter
    {
        /// <summary>
        /// Where a named field starts in the buffer. Only recorded in the editor, when FieldLog is set.
        /// </summary>
        public struct FFieldMark
        {
            public int Offset;
            public string Name;
        }

        private const int DefaultCapacity = 4 * 1024;

        /// <summary>
        /// Bytes BeginObject writes before an object's own values (type id + length), or 0 when guards are off
        /// </summary>
        public static int ObjectHeaderSize => EHRollbackSettings.GuardsEnabled ? 2 * sizeof(int) : 0;
        private const int MaxObjectDepth = 8;

        public byte[] Buffer { get; private set; }
        public int Position { get; private set; }

        /// <summary>
        /// Editor only. When not null, every write that passes a Name records where it starts. Cleared by Begin.
        /// </summary>
        public List<FFieldMark> FieldLog;

        /// <summary>
        /// Where WriteEvent and WriteAsset store references: the LocalReferences of the snapshot being written
        /// </summary>
        public List<object> LocalReferences;

        private readonly int[] ObjectStarts = new int[MaxObjectDepth];
        private int ObjectDepth;

        /// <summary>
        /// Start writing at the beginning of Buffer. Pass the buffer of the save slot you are writing into (or null to
        /// create one). If it is too small a bigger one is created: read it back from Buffer when you are done.
        /// </summary>
        public void Begin(byte[] TargetBuffer)
        {
            Buffer = TargetBuffer ?? new byte[DefaultCapacity];
            Position = 0;
            ObjectDepth = 0;
            FieldLog?.Clear();
        }

        #region objects
        /// <summary>
        /// Debug guard around one serializable's state. In the editor and development builds this writes the type id
        /// and the byte length, so EHStateReader can tell exactly which object's WriteState/ReadState disagree.
        /// In release builds it writes nothing. Saves are only ever read by the same build that wrote them.
        /// </summary>
        public void BeginObject(int TypeId)
        {
            if (!EHRollbackSettings.GuardsEnabled) return;
            if (ObjectDepth >= MaxObjectDepth)
            {
                Debug.LogError($"EHStateWriter: objects nested deeper than {MaxObjectDepth}");
                return;
            }
            Write(TypeId);
            ObjectStarts[ObjectDepth++] = Position;
            Write(0); // Length, filled in by EndObject
        }

        public void EndObject()
        {
            if (!EHRollbackSettings.GuardsEnabled || ObjectDepth == 0) return;
            int LengthPosition = ObjectStarts[--ObjectDepth];
            int Length = Position - LengthPosition - sizeof(int);
            PutInt32(Buffer, LengthPosition, Length);
        }
        #endregion objects

        #region primitives
        public void Write(int Value, string Name = null)
        {
            MarkField(Name);
            int At = Reserve(4);
            PutInt32(Buffer, At, Value);
        }

        public void Write(uint Value, string Name = null)
        {
            MarkField(Name);
            int At = Reserve(4);
            PutInt32(Buffer, At, unchecked((int)Value));
        }

        public void Write(short Value, string Name = null)
        {
            MarkField(Name);
            int At = Reserve(2);
            Buffer[At] = (byte)Value;
            Buffer[At + 1] = (byte)(Value >> 8);
        }

        public void Write(ushort Value, string Name = null)
        {
            MarkField(Name);
            int At = Reserve(2);
            Buffer[At] = (byte)Value;
            Buffer[At + 1] = (byte)(Value >> 8);
        }

        public void Write(long Value, string Name = null)
        {
            MarkField(Name);
            int At = Reserve(8);
            PutInt32(Buffer, At, unchecked((int)Value));
            PutInt32(Buffer, At + 4, unchecked((int)(Value >> 32)));
        }

        public void Write(ulong Value, string Name = null)
        {
            MarkField(Name);
            int At = Reserve(8);
            PutInt32(Buffer, At, unchecked((int)Value));
            PutInt32(Buffer, At + 4, unchecked((int)(Value >> 32)));
        }

        public void Write(byte Value, string Name = null)
        {
            MarkField(Name);
            int At = Reserve(1);
            Buffer[At] = Value;
        }

        public void Write(bool Value, string Name = null)
        {
            MarkField(Name);
            int At = Reserve(1);
            Buffer[At] = Value ? (byte)1 : (byte)0;
        }

        public void Write(float Value, string Name = null)
        {
            MarkField(Name);
            int At = Reserve(4);
            PutInt32(Buffer, At, BitConverter.SingleToInt32Bits(Value));
        }
        #endregion primitives

        #region game types
        public void Write(FVector2 Value, string Name = null)
        {
            MarkField(Name);
            Write(Value.X);
            Write(Value.Y);
        }

        public void Write(FVector2Int Value, string Name = null)
        {
            MarkField(Name);
            Write(Value.X);
            Write(Value.Y);
        }

        public void Write(FRect2D Value, string Name = null)
        {
            MarkField(Name);
            Write(Value.RectPosition);
            Write(Value.RectSize);
        }

        public void Write(Color Value, string Name = null)
        {
            MarkField(Name);
            Write(Value.r);
            Write(Value.g);
            Write(Value.b);
            Write(Value.a);
        }
        #endregion game types

        #region references and collections
        /// <summary>
        /// Writes a reference to another registered serializable as its SimId (-1 for null). The object must be
        /// registered with the EHGameSerializationManager, or it can not be found again when the save is loaded.
        /// </summary>
        public void WriteRef(ISerializable Value, string Name = null)
        {
            MarkField(Name);
            int SimId = -1;
            // Unity objects that were destroyed compare equal to null
            if (Value != null && !(Value is UnityEngine.Object UnityObject && UnityObject == null))
            {
                SimId = Value.SimId;
                if (SimId < 0)
                {
                    Debug.LogError($"EHStateWriter: {Value.GetType().Name} is referenced by saved state but was " +
                                   $"never registered for rollback (field {Name ?? "<unnamed>"}). It will load as null.");
                }
            }
            Write(SimId);
        }

        /// <summary>
        /// Saves a delegate (UnityAction etc.) whose subscribers change during a match. Read it with
        /// EHStateReader.ReadEvent. Only its index is written, so this can't be sent to another machine, and the
        /// rollback test does not notice when the subscribers differ.
        /// </summary>
        public void WriteEvent(Delegate Value, string Name = null)
        {
            WriteLocalReference(Value, Name);
        }

        /// <summary>
        /// Saves a reference to a Unity asset (ScriptableObject, AudioClip...). Read it with EHStateReader.ReadAsset.
        /// Has the same limits as WriteEvent.
        /// </summary>
        public void WriteAsset(UnityEngine.Object Value, string Name = null)
        {
            WriteLocalReference(Value, Name);
        }

        private void WriteLocalReference(object Value, string Name)
        {
            MarkField(Name);
            if (LocalReferences == null)
            {
                Write(-1);
                return;
            }
            // Null is stored too, so the index only depends on how many references were written before this one
            Write(LocalReferences.Count);
            LocalReferences.Add(Value);
        }

        /// <summary>
        /// Count of a collection, written before its items
        /// </summary>
        public void WriteCount(int Count, string Name = null)
        {
            Write(Count, Name);
        }

        /// <summary>
        /// Writes the count, then the SimId of each item. Read it with EHStateReader.ReadRefListInto
        /// </summary>
        public void WriteRefList<T>(List<T> Values, string Name = null) where T : class, ISerializable
        {
            MarkField(Name);
            int Count = Values?.Count ?? 0;
            Write(Count);
            for (int i = 0; i < Count; ++i)
            {
                WriteRef(Values[i]);
            }
        }

        /// <summary>
        /// Writes the length, then the SimId of each element. Read it with EHStateReader.ReadRefArrayInPlace
        /// </summary>
        public void WriteRefArray<T>(T[] Values, string Name = null) where T : class, ISerializable
        {
            MarkField(Name);
            int Count = Values?.Length ?? 0;
            Write(Count);
            for (int i = 0; i < Count; ++i)
            {
                WriteRef(Values[i]);
            }
        }

        public void Write(int[] Values, string Name = null)
        {
            MarkField(Name);
            int Count = Values?.Length ?? 0;
            Write(Count);
            for (int i = 0; i < Count; ++i)
            {
                Write(Values[i]);
            }
        }

        public void Write(List<int> Values, string Name = null)
        {
            MarkField(Name);
            int Count = Values?.Count ?? 0;
            Write(Count);
            for (int i = 0; i < Count; ++i)
            {
                Write(Values[i]);
            }
        }
        #endregion references and collections

        /// <summary>
        /// Makes room for ByteCount bytes and returns where they start. It can replace Buffer with a bigger array, so
        /// always call it BEFORE reading Buffer (int At = Reserve(4); Buffer[At] = ...), never inside the same expression.
        /// </summary>
        private int Reserve(int ByteCount)
        {
            int Required = Position + ByteCount;
            if (Required > Buffer.Length)
            {
                byte[] Bigger = new byte[Math.Max(Buffer.Length * 2, Required)];
                System.Buffer.BlockCopy(Buffer, 0, Bigger, 0, Position);
                Buffer = Bigger;
            }
            int Start = Position;
            Position = Required;
            return Start;
        }

        private static void PutInt32(byte[] Target, int At, int Value)
        {
            Target[At] = (byte)Value;
            Target[At + 1] = (byte)(Value >> 8);
            Target[At + 2] = (byte)(Value >> 16);
            Target[At + 3] = (byte)(Value >> 24);
        }

        [Conditional("UNITY_EDITOR")]
        private void MarkField(string Name)
        {
            if (Name != null && FieldLog != null)
            {
                FieldLog.Add(new FFieldMark() { Offset = Position, Name = Name });
            }
        }
    }
}
