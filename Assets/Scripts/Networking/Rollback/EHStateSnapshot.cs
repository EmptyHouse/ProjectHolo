using System;
using System.Collections.Generic;

namespace EmptyHouseGames.ProjectHolo.Network
{
    /// <summary>
    /// The saved state of every registered serializable at one moment. Each ring-buffer slot of the
    /// EHGameSerializationManager owns one and reuses it for every save, so saving allocates nothing once warm.
    ///
    /// While the migration to binary state is in progress (Docs/RollbackStateSaving.md) a snapshot holds both kinds:
    ///  - Serializables that implement IRollbackState are written into Bytes. Offsets[i]/Ends[i] give their range.
    ///  - Every other serializable keeps a cloned EHStateHolder in Holders[i] (and Offsets[i] is -1).
    /// Index i is the serializable's index in the registration list (its SimId).
    /// </summary>
    public sealed class EHStateSnapshot
    {
        public byte[] Bytes = new byte[4 * 1024];
        public int Length;
        public int Count;
        public int[] Offsets = new int[0];
        public int[] Ends = new int[0];
        public EHStateHolder[] Holders = new EHStateHolder[0];
        /// <summary>
        /// Delegates and Unity assets saved with EHStateWriter.WriteEvent/WriteAsset. They can't be turned into bytes, so
        /// the bytes hold an index into this list. They never change during a match, so the reference is a full copy.
        /// </summary>
        public readonly List<object> LocalReferences = new List<object>();
        /// <summary>
        /// Hash of Bytes. Covers only the serializables saved as bytes, not the EHStateHolder ones.
        /// </summary>
        public ulong Checksum;
        /// <summary>
        /// Editor only: where each named field starts in Bytes, to report which field differs. Null in builds.
        /// </summary>
        public List<EHStateWriter.FFieldMark> Fields;

        public EHStateSnapshot()
        {
#if UNITY_EDITOR
            Fields = new List<EHStateWriter.FFieldMark>();
#endif
        }

        /// <summary>
        /// Makes room for Count serializables. Only allocates when there are more serializables than ever before.
        /// </summary>
        public void Prepare(int NewCount)
        {
            int PreviousCount = Count;
            Count = NewCount;
            Length = 0;
            Checksum = 0;
            LocalReferences.Clear();
            if (Offsets.Length < NewCount)
            {
                int Capacity = Math.Max(NewCount, Offsets.Length * 2);
                Offsets = new int[Capacity];
                Ends = new int[Capacity];
                Holders = new EHStateHolder[Capacity];
            }
            // Drop references from a previous, longer save so they can be collected
            for (int i = NewCount; i < PreviousCount && i < Holders.Length; ++i)
            {
                Holders[i] = null;
            }
        }

        public bool IsBinary(int Index) => Index >= 0 && Index < Count && Offsets[Index] >= 0;

        public int ObjectLength(int Index) => IsBinary(Index) ? Ends[Index] - Offsets[Index] : 0;

        /// <summary>
        /// Hash of one serializable's bytes. 0 for a serializable saved as an EHStateHolder.
        /// </summary>
        public ulong ObjectChecksum(int Index)
        {
            return IsBinary(Index) ? EHStateHash.Compute(Bytes, Offsets[Index], ObjectLength(Index)) : 0;
        }

        /// <summary>
        /// True if this serializable was saved as bytes in both snapshots and the bytes are identical
        /// </summary>
        public bool BinaryObjectEquals(int Index, EHStateSnapshot Other)
        {
            if (!IsBinary(Index) || !Other.IsBinary(Index)) return false;
            int Length = ObjectLength(Index);
            return Length == Other.ObjectLength(Index) && BytesEqual(Bytes, Offsets[Index], Other.Bytes, Other.Offsets[Index], Length);
        }

        /// <summary>
        /// Debug helper. Names the fields of one binary serializable whose bytes differ between the two snapshots,
        /// using the field names passed to EHStateWriter (editor only). Allocates; only call it to report a failure.
        /// </summary>
        public string DescribeBinaryDifference(int Index, EHStateSnapshot Other)
        {
            if (!IsBinary(Index) || !Other.IsBinary(Index)) return "(saved as bytes in only one of the two states)";

            List<string> Changed = new List<string>();
            int Start = Offsets[Index], End = Ends[Index];
            int OtherStart = Other.Offsets[Index], OtherEnd = Other.Ends[Index];
            List<EHStateWriter.FFieldMark> MyFields = FieldsInRange(Start, End);
            List<EHStateWriter.FFieldMark> OtherFields = Other.FieldsInRange(OtherStart, OtherEnd);

            bool SameLayout = MyFields.Count == OtherFields.Count;
            for (int f = 0; SameLayout && f < MyFields.Count; ++f)
            {
                SameLayout = MyFields[f].Name == OtherFields[f].Name &&
                             MyFields[f].Offset - Start == OtherFields[f].Offset - OtherStart;
            }

            if (SameLayout && End - Start == OtherEnd - OtherStart)
            {
                // Bytes before the first named field (the object guard, unnamed values)
                int FirstFieldOffset = MyFields.Count > 0 ? MyFields[0].Offset : End;
                if (!RangeEquals(Start, FirstFieldOffset, Other, OtherStart))
                {
                    Changed.Add("(unnamed values before the first named field)");
                }
                for (int f = 0; f < MyFields.Count; ++f)
                {
                    int FieldStart = MyFields[f].Offset;
                    int FieldEnd = f + 1 < MyFields.Count ? MyFields[f + 1].Offset : End;
                    if (!RangeEquals(FieldStart, FieldEnd, Other, OtherFields[f].Offset))
                    {
                        Changed.Add(MyFields[f].Name);
                    }
                }
                return Changed.Count > 0 ? string.Join(", ", Changed) : "(no difference)";
            }

            // Different size or layout (a collection changed length). Report the first field that differs. Skip the
            // object header: its length always differs when the size does.
            int Common = Math.Min(End - Start, OtherEnd - OtherStart);
            int FirstDifference = Math.Min(EHStateWriter.ObjectHeaderSize, Common);
            while (FirstDifference < Common && Bytes[Start + FirstDifference] == Other.Bytes[OtherStart + FirstDifference])
            {
                ++FirstDifference;
            }
            string FieldName = "(unnamed value)";
            for (int f = 0; f < MyFields.Count; ++f)
            {
                if (MyFields[f].Offset - Start <= FirstDifference) FieldName = MyFields[f].Name;
            }
            return $"{FieldName} and everything after it (size {End - Start} vs {OtherEnd - OtherStart} bytes)";
        }

        /// <summary>
        /// Debug helper. A copy that does not change when this snapshot's slot is saved over. Allocates.
        /// </summary>
        public EHStateSnapshot CloneForDebug()
        {
            EHStateSnapshot Copy = new EHStateSnapshot
            {
                Bytes = new byte[Math.Max(Length, 1)],
                Length = Length,
                Count = Count,
                Offsets = (int[])Offsets.Clone(),
                Ends = (int[])Ends.Clone(),
                // Saved holders are never changed (loading hands out clones), so copying the array is enough
                Holders = (EHStateHolder[])Holders.Clone(),
                Checksum = Checksum,
            };
            Buffer.BlockCopy(Bytes, 0, Copy.Bytes, 0, Length);
            if (Fields != null) Copy.Fields = new List<EHStateWriter.FFieldMark>(Fields);
            return Copy;
        }

        private List<EHStateWriter.FFieldMark> FieldsInRange(int Start, int End)
        {
            List<EHStateWriter.FFieldMark> Result = new List<EHStateWriter.FFieldMark>();
            if (Fields == null) return Result;
            foreach (EHStateWriter.FFieldMark Field in Fields)
            {
                if (Field.Offset >= Start && Field.Offset < End) Result.Add(Field);
            }
            return Result;
        }

        private bool RangeEquals(int Start, int End, EHStateSnapshot Other, int OtherStart)
        {
            return BytesEqual(Bytes, Start, Other.Bytes, OtherStart, End - Start);
        }

        private static bool BytesEqual(byte[] A, int AStart, byte[] B, int BStart, int Count)
        {
            for (int i = 0; i < Count; ++i)
            {
                if (A[AStart + i] != B[BStart + i]) return false;
            }
            return true;
        }
    }
}
