using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;
using EmptyHouseGames.ProjectHolo;
using EmptyHouseGames.ProjectHolo.Network;

/// <summary>
/// EditMode tests for the binary rollback state (EHStateWriter / EHStateReader / EHStateHash).
/// Run them from Window > General > Test Runner > EditMode.
/// </summary>
public class EHRollbackStateTests
{
    private class FakeSerializable : ISerializable
    {
        public int SimId { get; set; } = -1;
        public EHStateHolder SaveStateHolder() => null;
        public void LoadStateHolder(EHStateHolder ReloadState) { }
    }

    private class OtherFakeSerializable : ISerializable
    {
        public int SimId { get; set; } = -1;
        public EHStateHolder SaveStateHolder() => null;
        public void LoadStateHolder(EHStateHolder ReloadState) { }
    }

    private class FakeResolver : IEHSimIdResolver
    {
        public readonly List<ISerializable> Registered = new List<ISerializable>();

        public T Register<T>(T Serializable) where T : ISerializable
        {
            Serializable.SimId = Registered.Count;
            Registered.Add(Serializable);
            return Serializable;
        }

        public ISerializable ResolveSimId(int SimId) =>
            SimId >= 0 && SimId < Registered.Count ? Registered[SimId] : null;
    }

    private EHStateWriter Writer;
    private EHStateReader Reader;
    private FakeResolver Resolver;

    [SetUp]
    public void SetUp()
    {
        Writer = new EHStateWriter();
        Reader = new EHStateReader();
        Resolver = new FakeResolver();
        Writer.Begin(new byte[16]);
    }

    private void BeginRead() => Reader.Begin(Writer.Buffer, Writer.Position, Resolver);

    [Test]
    public void Primitives_RoundTrip()
    {
        Writer.Write(-123456);
        Writer.Write(uint.MaxValue);
        Writer.Write((short)-321);
        Writer.Write((ushort)65000);
        Writer.Write(long.MinValue);
        Writer.Write(ulong.MaxValue);
        Writer.Write((byte)200);
        Writer.Write(true);
        Writer.Write(false);
        Writer.Write(3.14159f);
        Writer.Write(-0f);
        Writer.Write(float.NaN);

        BeginRead();
        Assert.AreEqual(-123456, Reader.ReadInt());
        Assert.AreEqual(uint.MaxValue, Reader.ReadUInt());
        Assert.AreEqual((short)-321, Reader.ReadShort());
        Assert.AreEqual((ushort)65000, Reader.ReadUShort());
        Assert.AreEqual(long.MinValue, Reader.ReadLong());
        Assert.AreEqual(ulong.MaxValue, Reader.ReadULong());
        Assert.AreEqual((byte)200, Reader.ReadByte());
        Assert.IsTrue(Reader.ReadBool());
        Assert.IsFalse(Reader.ReadBool());
        Assert.AreEqual(3.14159f, Reader.ReadFloat());
        // Floats are stored by their bits, so -0 stays -0 and NaN stays NaN
        Assert.AreEqual(System.BitConverter.SingleToInt32Bits(-0f), System.BitConverter.SingleToInt32Bits(Reader.ReadFloat()));
        Assert.IsTrue(float.IsNaN(Reader.ReadFloat()));
        Assert.IsTrue(Reader.IsAtEnd);
    }

    [Test]
    public void GameTypes_RoundTrip()
    {
        FRect2D Rect = new FRect2D() { RectPosition = new FVector2(1.5f, -2f), RectSize = new FVector2(3f, 4f) };
        Writer.Write(new FVector2(1.25f, -7.5f));
        Writer.Write(new FVector2Int(-3, 9));
        Writer.Write(Rect);
        Writer.Write(new Color(0.1f, 0.2f, 0.3f, 0.4f));

        BeginRead();
        FVector2 V = Reader.ReadVector2();
        Assert.AreEqual(1.25f, V.X);
        Assert.AreEqual(-7.5f, V.Y);
        FVector2Int VI = Reader.ReadVector2Int();
        Assert.AreEqual(-3, VI.X);
        Assert.AreEqual(9, VI.Y);
        FRect2D R = Reader.ReadRect();
        Assert.AreEqual(Rect.RectPosition.X, R.RectPosition.X);
        Assert.AreEqual(Rect.RectPosition.Y, R.RectPosition.Y);
        Assert.AreEqual(Rect.RectSize.X, R.RectSize.X);
        Assert.AreEqual(Rect.RectSize.Y, R.RectSize.Y);
        Assert.AreEqual(Rect.MinBounds.X, R.MinBounds.X);
        Assert.AreEqual(Rect.MaxBounds.Y, R.MaxBounds.Y);
        Assert.AreEqual(new Color(0.1f, 0.2f, 0.3f, 0.4f), Reader.ReadColor());
    }

    [Test]
    public void Buffer_GrowsAndKeepsData()
    {
        // SetUp gave the writer a 16 byte buffer
        for (int i = 0; i < 1000; ++i) Writer.Write(i);
        Assert.GreaterOrEqual(Writer.Buffer.Length, 4000);

        BeginRead();
        for (int i = 0; i < 1000; ++i) Assert.AreEqual(i, Reader.ReadInt());
    }

    [Test]
    public void References_RoundTripAsSimIds()
    {
        FakeSerializable A = Resolver.Register(new FakeSerializable());
        FakeSerializable B = Resolver.Register(new FakeSerializable());
        Writer.WriteRef(B);
        Writer.WriteRef(null);
        Writer.WriteRef(A);

        BeginRead();
        Assert.AreSame(B, Reader.ReadRef<FakeSerializable>());
        Assert.IsNull(Reader.ReadRef<FakeSerializable>());
        Assert.AreSame(A, Reader.ReadRef<FakeSerializable>());
    }

    [Test]
    public void References_WrongTypeOrUnknownIdLogsError()
    {
        OtherFakeSerializable Other = Resolver.Register(new OtherFakeSerializable());
        Writer.WriteRef(Other);
        Writer.Write(99); // a SimId that is not registered

        BeginRead();
        LogAssert.Expect(LogType.Error, new Regex("expected FakeSerializable"));
        Assert.IsNull(Reader.ReadRef<FakeSerializable>());
        LogAssert.Expect(LogType.Error, new Regex("no serializable is registered with SimId 99"));
        Assert.IsNull(Reader.ReadRef<FakeSerializable>());
    }

    [Test]
    public void References_UnregisteredObjectLogsErrorAndLoadsNull()
    {
        LogAssert.Expect(LogType.Error, new Regex("never registered"));
        Writer.WriteRef(new FakeSerializable());
        BeginRead();
        Assert.IsNull(Reader.ReadRef<FakeSerializable>());
    }

    [Test]
    public void RefList_IsReadIntoTheSameList()
    {
        FakeSerializable A = Resolver.Register(new FakeSerializable());
        FakeSerializable B = Resolver.Register(new FakeSerializable());
        Writer.WriteRefList(new List<FakeSerializable>() { A, B, A });

        List<FakeSerializable> Live = new List<FakeSerializable>() { B };
        BeginRead();
        Reader.ReadRefListInto(Live);
        CollectionAssert.AreEqual(new[] { A, B, A }, Live);
    }

    [Test]
    public void RefArray_IsOverwrittenInPlace()
    {
        FakeSerializable A = Resolver.Register(new FakeSerializable());
        Writer.WriteRefArray(new FakeSerializable[] { null, A });

        FakeSerializable[] Live = new FakeSerializable[] { A, null };
        FakeSerializable[] SameArray = Live;
        BeginRead();
        Reader.ReadRefArrayInPlace(Live);
        Assert.AreSame(SameArray, Live);
        Assert.IsNull(Live[0]);
        Assert.AreSame(A, Live[1]);
    }

    [Test]
    public void RefArray_LengthMismatchLogsError()
    {
        FakeSerializable A = Resolver.Register(new FakeSerializable());
        Writer.WriteRefArray(new FakeSerializable[] { A, A, A });

        FakeSerializable[] Live = new FakeSerializable[2];
        BeginRead();
        LogAssert.Expect(LogType.Error, new Regex("Fixed-size arrays must keep their size"));
        Reader.ReadRefArrayInPlace(Live);
        Assert.AreSame(A, Live[0]);
        Assert.AreSame(A, Live[1]);
        Assert.IsTrue(Reader.IsAtEnd);
    }

    [Test]
    public void IntCollections_RoundTrip()
    {
        Writer.Write(new[] { 5, 6, 7 });
        Writer.Write(new List<int>() { 1, 2 });

        int[] LiveArray = new int[3];
        List<int> LiveList = new List<int>() { 9, 9, 9, 9 };
        BeginRead();
        Reader.ReadArrayInPlace(LiveArray);
        Reader.ReadListInto(LiveList);
        CollectionAssert.AreEqual(new[] { 5, 6, 7 }, LiveArray);
        CollectionAssert.AreEqual(new[] { 1, 2 }, LiveList);
    }

    [Test]
    public void ObjectGuard_ReportsMismatchAndRecovers()
    {
        if (!EHRollbackSettings.GuardsEnabled) Assert.Ignore("Guards are only on in the editor/development builds");
        int TypeId = EHRollbackSettings.GetTypeId(typeof(FakeSerializable));

        Writer.BeginObject(TypeId);
        Writer.Write(1);
        Writer.Write(2);
        Writer.EndObject();
        Writer.Write(42); // the next object's data

        BeginRead();
        Reader.BeginObject(TypeId, "Broken object");
        Reader.ReadInt(); // reads one value less than it wrote
        LogAssert.Expect(LogType.Error, new Regex("Broken object read 4 bytes but wrote 8"));
        Reader.EndObject();
        // The reader skipped the rest of the broken object, so what follows still reads correctly
        Assert.AreEqual(42, Reader.ReadInt());
    }

    [Test]
    public void ObjectGuard_ReportsWrongType()
    {
        if (!EHRollbackSettings.GuardsEnabled) Assert.Ignore("Guards are only on in the editor/development builds");
        Writer.BeginObject(EHRollbackSettings.GetTypeId(typeof(FakeSerializable)));
        Writer.EndObject();

        BeginRead();
        LogAssert.Expect(LogType.Error, new Regex("expected state of Other"));
        Reader.BeginObject(EHRollbackSettings.GetTypeId(typeof(OtherFakeSerializable)), "Other");
        Reader.EndObject();
    }

    [Test]
    public void FieldLog_RecordsNamedFields()
    {
        Writer.FieldLog = new List<EHStateWriter.FFieldMark>();
        Writer.Begin(Writer.Buffer);
        Writer.Write(1, "Health");
        Writer.Write(new FVector2(1, 2), "Velocity");
        Writer.Write(true);

        Assert.AreEqual(2, Writer.FieldLog.Count);
        Assert.AreEqual("Health", Writer.FieldLog[0].Name);
        Assert.AreEqual(0, Writer.FieldLog[0].Offset);
        Assert.AreEqual("Velocity", Writer.FieldLog[1].Name);
        Assert.AreEqual(4, Writer.FieldLog[1].Offset);
    }

    [Test]
    public void Hash_IsDeterministicAndSensitive()
    {
        byte[] Data = new byte[37];
        for (int i = 0; i < Data.Length; ++i) Data[i] = (byte)(i * 7);

        ulong Hash = EHStateHash.Compute(Data, Data.Length);
        Assert.AreEqual(Hash, EHStateHash.Compute((byte[])Data.Clone(), Data.Length));

        // Changing any single bit, in the 8-byte blocks, the 4-byte tail or the last bytes, changes the hash
        for (int i = 0; i < Data.Length; ++i)
        {
            byte[] Changed = (byte[])Data.Clone();
            Changed[i] ^= 1;
            Assert.AreNotEqual(Hash, EHStateHash.Compute(Changed, Changed.Length), $"byte {i}");
        }
        // Only the given length is hashed
        Assert.AreNotEqual(Hash, EHStateHash.Compute(Data, Data.Length - 1));
    }

    [Test]
    public void HashString_IsStable()
    {
        // FNV-1a of "a". Must never change: type ids in saves depend on it
        Assert.AreEqual(unchecked((int)0xE40C292Cu), EHStateHash.HashString("a"));
        Assert.AreEqual(EHStateHash.HashString("EHPhysics2D"), EHStateHash.HashString("EHPhysics2D"));
        Assert.AreNotEqual(EHStateHash.HashString("EHPhysics2D"), EHStateHash.HashString("EHPhysics2E"));
    }

    [Test]
    public void SaveAndLoad_DoNotAllocateOnceWarm()
    {
        FakeSerializable A = Resolver.Register(new FakeSerializable());
        List<FakeSerializable> Refs = new List<FakeSerializable>() { A, A };
        List<FakeSerializable> LiveRefs = new List<FakeSerializable>(4);
        byte[] Buffer = new byte[1024];

        void SaveAndLoad()
        {
            Writer.Begin(Buffer);
            Writer.BeginObject(1);
            Writer.Write(1.5f, "X");
            Writer.Write(new FVector2(1, 2));
            Writer.WriteRef(A);
            Writer.WriteRefList(Refs);
            Writer.EndObject();
            EHStateHash.Compute(Writer.Buffer, Writer.Position);

            Reader.Begin(Writer.Buffer, Writer.Position, Resolver);
            Reader.BeginObject(1, "Test");
            Reader.ReadFloat();
            Reader.ReadVector2();
            Reader.ReadRef<FakeSerializable>();
            Reader.ReadRefListInto(LiveRefs);
            Reader.EndObject();
        }

        SaveAndLoad(); // warm up (JIT, list capacity)
        Assert.That(() => SaveAndLoad(), Is.Not.AllocatingGCMemory());
    }
}
