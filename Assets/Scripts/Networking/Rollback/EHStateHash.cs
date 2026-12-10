using System;
using System.Buffers.Binary;

namespace EmptyHouseGames.ProjectHolo.Network
{
    /// <summary>
    /// Fast, deterministic 64 bit hashes for rollback. Compute hashes a saved state (the bytes EHStateWriter wrote):
    /// two saves hash the same only if every byte is the same, so this is the checksum used to check a replay and,
    /// online, to detect a desync. It hashes 8 bytes per step (an xxHash64-style mix) and allocates nothing.
    ///
    /// Do not use string.GetHashCode or object.GetHashCode for anything that must match between runs or machines:
    /// they are allowed to change. Use HashString here instead.
    /// </summary>
    public static class EHStateHash
    {
        private const ulong Prime1 = 11400714785074694791UL;
        private const ulong Prime2 = 14029467366897019727UL;
        private const ulong Prime3 = 1609587929392839161UL;
        private const ulong Prime4 = 9650029242287828579UL;
        private const ulong Prime5 = 2870177450012600261UL;

        /// <summary>
        /// Hash of the first Length bytes of Data, from Offset
        /// </summary>
        public static ulong Compute(byte[] Data, int Offset, int Length, ulong Seed = 0)
        {
            if (Data == null) return Seed;
            ReadOnlySpan<byte> Span = new ReadOnlySpan<byte>(Data, Offset, Length);
            ulong Hash = Seed + Prime5 + (ulong)Length;

            int Index = 0;
            for (; Index + 8 <= Span.Length; Index += 8)
            {
                ulong Word = BinaryPrimitives.ReadUInt64LittleEndian(Span.Slice(Index, 8));
                Hash ^= Round(Word);
                Hash = RotateLeft(Hash, 27) * Prime1 + Prime4;
            }
            if (Index + 4 <= Span.Length)
            {
                Hash ^= BinaryPrimitives.ReadUInt32LittleEndian(Span.Slice(Index, 4)) * Prime1;
                Hash = RotateLeft(Hash, 23) * Prime2 + Prime3;
                Index += 4;
            }
            for (; Index < Span.Length; ++Index)
            {
                Hash ^= Span[Index] * Prime5;
                Hash = RotateLeft(Hash, 11) * Prime1;
            }
            return Avalanche(Hash);
        }

        public static ulong Compute(byte[] Data, int Length) => Compute(Data, 0, Length);

        /// <summary>
        /// Stable hash of a string (FNV-1a over its characters). Same result in every run, build and platform.
        /// </summary>
        public static int HashString(string Value)
        {
            if (Value == null) return 0;
            uint Hash = 2166136261;
            for (int i = 0; i < Value.Length; ++i)
            {
                Hash = (Hash ^ Value[i]) * 16777619;
            }
            return unchecked((int)Hash);
        }

        private static ulong Round(ulong Input)
        {
            ulong Acc = Input * Prime2;
            Acc = RotateLeft(Acc, 31);
            return Acc * Prime1;
        }

        private static ulong Avalanche(ulong Hash)
        {
            Hash ^= Hash >> 33;
            Hash *= Prime2;
            Hash ^= Hash >> 29;
            Hash *= Prime3;
            Hash ^= Hash >> 32;
            return Hash;
        }

        private static ulong RotateLeft(ulong Value, int Bits) => (Value << Bits) | (Value >> (64 - Bits));
    }
}
