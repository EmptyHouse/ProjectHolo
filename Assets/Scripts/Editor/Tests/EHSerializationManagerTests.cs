using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;
using EmptyHouseGames.ProjectHolo;
using EmptyHouseGames.ProjectHolo.CharacterComponent;
using EmptyHouseGames.ProjectHolo.DataTables;
using EmptyHouseGames.ProjectHolo.GameplayEffects;
using EmptyHouseGames.ProjectHolo.Network;

/// <summary>
/// EditMode tests for EHGameSerializationManager saving through both paths at once (Phase 2 of
/// Docs/RollbackStateSaving.md): IRollbackState objects as bytes, all others as cloned EHStateHolders.
/// </summary>
public class EHSerializationManagerTests
{
    /// <summary>
    /// A migrated serializable: saved as bytes, with a reference and a list of references to other serializables
    /// </summary>
    private class BinaryThing : ISerializable, IRollbackState
    {
        public int SimId { get; set; } = -1;
        public bool UsesBinaryState { get; set; } = true;
        public int Health;
        public FVector2 Velocity;
        public BinaryThing Target;
        public readonly List<BinaryThing> Touched = new List<BinaryThing>(4);
        public Action OnHit;

        public void WriteState(EHStateWriter Writer)
        {
            Writer.Write(Health, nameof(Health));
            Writer.Write(Velocity, nameof(Velocity));
            Writer.WriteRef(Target, nameof(Target));
            Writer.WriteRefList(Touched, nameof(Touched));
            Writer.WriteEvent(OnHit, nameof(OnHit));
        }

        public void ReadState(EHStateReader Reader)
        {
            Health = Reader.ReadInt();
            Velocity = Reader.ReadVector2();
            Target = Reader.ReadRef<BinaryThing>();
            Reader.ReadRefListInto(Touched);
            OnHit = Reader.ReadEvent<Action>();
        }

        // Not used once IRollbackState is implemented
        public EHStateHolder SaveStateHolder() => new EHStateHolder();
        public void LoadStateHolder(EHStateHolder ReloadState) { }
    }

    /// <summary>
    /// A serializable that has not been migrated yet: saved as a cloned EHStateHolder
    /// </summary>
    private class LegacyThing : ISerializable
    {
        private class LegacyState : EHStateHolder
        {
            public int Value;
        }

        public int SimId { get; set; } = -1;
        private LegacyState State = new LegacyState();
        public int Value { get => State.Value; set => State.Value = value; }

        public EHStateHolder SaveStateHolder() => State;
        public void LoadStateHolder(EHStateHolder ReloadState) => State = (LegacyState)ReloadState;
    }

    /// <summary>
    /// Writes one value fewer than it reads, to check the error is reported by name
    /// </summary>
    private class BrokenThing : ISerializable, IRollbackState
    {
        public int SimId { get; set; } = -1;
        public bool UsesBinaryState => true;
        public void WriteState(EHStateWriter Writer) => Writer.Write(1);
        public void ReadState(EHStateReader Reader) { Reader.ReadInt(); Reader.ReadInt(); }
        public EHStateHolder SaveStateHolder() => null;
        public void LoadStateHolder(EHStateHolder ReloadState) { }
    }

    private EHGameSerializationManager Manager;
    private BinaryThing A, B;
    private LegacyThing Legacy;

    [SetUp]
    public void SetUp()
    {
        Manager = new EHGameSerializationManager();
        A = new BinaryThing() { Health = 100 };
        Legacy = new LegacyThing() { Value = 7 };
        B = new BinaryThing() { Health = 50 };
        Manager.AddSerializable(0, A);
        Manager.AddSerializable(0, Legacy);
        Manager.AddSerializable(0, B);
    }

    [Test]
    public void Register_GivesSimIdsInOrder()
    {
        Assert.AreEqual(0, A.SimId);
        Assert.AreEqual(1, Legacy.SimId);
        Assert.AreEqual(2, B.SimId);
        Assert.AreSame(B, Manager.ResolveSimId(2));
        Assert.IsNull(Manager.ResolveSimId(3));
        Assert.IsNull(Manager.ResolveSimId(-1));
    }

    [Test]
    public void SaveAndLoad_RestoresBothKinds()
    {
        A.Target = B;
        A.Touched.Add(B);
        A.Velocity = new FVector2(1, 2);
        Manager.SaveGameState(10, 10);

        // Change everything after the save
        A.Health = 1;
        A.Velocity = new FVector2(-5, -5);
        A.Target = null;
        A.Touched.Add(A);
        B.Health = 2;
        Legacy.Value = 99;
        List<BinaryThing> LiveList = A.Touched;

        Assert.IsTrue(Manager.LoadGameStateAtFrame(10, out int SavedTick));
        Assert.AreEqual(10, SavedTick);
        Assert.AreEqual(100, A.Health);
        Assert.AreEqual(1f, A.Velocity.X);
        Assert.AreSame(B, A.Target);
        Assert.AreSame(LiveList, A.Touched, "lists are refilled, not replaced");
        CollectionAssert.AreEqual(new[] { B }, A.Touched);
        Assert.AreEqual(50, B.Health);
        Assert.AreEqual(7, Legacy.Value);
    }

    [Test]
    public void Events_SubscriptionsAreRestored()
    {
        int HitsA = 0, HitsB = 0;
        Action AddToA = () => ++HitsA;
        Action AddToB = () => ++HitsB;
        A.OnHit += AddToA;
        Manager.SaveGameState(1, 1);

        // One subscriber leaves and others join after the save
        A.OnHit -= AddToA;
        A.OnHit += AddToB;
        B.OnHit += AddToB;
        Manager.SaveGameState(2, 2);

        Manager.LoadGameStateAtFrame(2, out _);
        A.OnHit.Invoke();
        Assert.AreEqual(0, HitsA);
        Assert.AreEqual(1, HitsB);

        Manager.LoadGameStateAtFrame(1, out _);
        A.OnHit.Invoke();
        Assert.AreEqual(1, HitsA);
        Assert.AreEqual(1, HitsB);
        Assert.IsNull(B.OnHit, "an event with no subscribers comes back with none");
    }

    [Test]
    public void HitData_RoundTripsIncludingAssets()
    {
        EHCameraShakeEffect Shake = ScriptableObject.CreateInstance<EHCameraShakeEffect>();
        try
        {
            FHitData Saved = new FHitData()
            {
                Damage = 1, Knockback = new Vector2(2, 3), BlockedKnockback = new Vector2(4, 5),
                InAirKnockback = new Vector2(6, 7), HitStunFrames = 8, TechStunFrames = 9, ShieldStunFrames = 10,
                HitFreezeFrames = 11, AttackType = EAttackType.Launcher, AttackHeight = EAttackHeight.Low,
                CameraShakeOverride = Shake,
            };
            List<object> References = new List<object>();
            EHStateWriter Writer = new EHStateWriter() { LocalReferences = References };
            Writer.Begin(null);
            Saved.WriteState(Writer);

            EHStateReader Reader = new EHStateReader() { LocalReferences = References };
            Reader.Begin(Writer.Buffer, Writer.Position, null);
            FHitData Loaded = new FHitData();
            Loaded.ReadState(Reader);

            // Compares every field, so a field added to FHitData but not to WriteState only passes while it is unset here
            Assert.AreEqual(Saved, Loaded);
            Assert.IsTrue(Reader.IsAtEnd);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(Shake);
        }
    }

    [Test]
    public void Load_CanBeRepeated()
    {
        Manager.SaveGameState(3, 3);
        for (int i = 0; i < 3; ++i)
        {
            A.Health = -i;
            Legacy.Value = -i;
            Assert.IsTrue(Manager.LoadGameStateAtFrame(3, out _));
            Assert.AreEqual(100, A.Health);
            Assert.AreEqual(7, Legacy.Value);
        }
    }

    [Test]
    public void Snapshot_MarksWhichObjectsAreBinary()
    {
        Manager.SaveGameState(1, 1);
        EHStateSnapshot Snapshot = Manager.PeekSavedStateAtFrame(1);
        Assert.AreEqual(3, Snapshot.Count);
        Assert.IsTrue(Snapshot.IsBinary(0));
        Assert.IsFalse(Snapshot.IsBinary(1));
        Assert.IsTrue(Snapshot.IsBinary(2));
        Assert.IsNull(Snapshot.Holders[0]);
        Assert.IsNotNull(Snapshot.Holders[1]);
    }

    [Test]
    public void UsesBinaryStateFalse_SavesThroughTheHolder()
    {
        A.UsesBinaryState = false;
        Manager.SaveGameState(1, 1);
        EHStateSnapshot Snapshot = Manager.PeekSavedStateAtFrame(1);
        Assert.IsFalse(Snapshot.IsBinary(0));
        Assert.IsTrue(Snapshot.IsBinary(2));
    }

    [Test]
    public void Checksum_FollowsBinaryState()
    {
        Manager.SaveGameState(1, 1);
        Manager.TryGetSavedChecksum(1, out ulong First);
        Manager.SaveGameState(2, 2);
        Manager.TryGetSavedChecksum(2, out ulong Same);
        A.Health = 101;
        Manager.SaveGameState(3, 3);
        Manager.TryGetSavedChecksum(3, out ulong Changed);

        Assert.AreEqual(First, Same);
        Assert.AreNotEqual(First, Changed);
        Assert.IsFalse(Manager.TryGetSavedChecksum(4, out _));
    }

    [Test]
    public void Difference_NamesTheChangedFields()
    {
        EHStateSnapshot Before = Manager.CaptureCurrentState();
        A.Velocity = new FVector2(0, 9);
        EHStateSnapshot After = Manager.CaptureCurrentState();

        Assert.IsTrue(Before.BinaryObjectEquals(2, After));
        Assert.IsFalse(Before.BinaryObjectEquals(0, After));
        Assert.AreEqual("Velocity", Before.DescribeBinaryDifference(0, After));
        Assert.AreNotEqual(Before.ObjectChecksum(0), After.ObjectChecksum(0));
        Assert.AreEqual(Before.ObjectChecksum(2), After.ObjectChecksum(2));
    }

    [Test]
    public void Difference_ReportsListThatChangedSize()
    {
        EHStateSnapshot Before = Manager.CaptureCurrentState();
        A.Touched.Add(B);
        EHStateSnapshot After = Manager.CaptureCurrentState();
        StringAssert.StartsWith("Touched", Before.DescribeBinaryDifference(0, After));
    }

    [Test]
    public void CloneForDebug_IsNotChangedByLaterSaves()
    {
        Manager.SaveGameState(5, 5);
        EHStateSnapshot Copy = Manager.PeekSavedStateAtFrame(5).CloneForDebug();
        A.Health = 0;
        Manager.SaveGameState(5 + EHGameSerializationManager.MaxRollbackFrames, 5 + EHGameSerializationManager.MaxRollbackFrames);
        EHStateSnapshot SameSlot = Manager.PeekSavedStateAtFrame(5 + EHGameSerializationManager.MaxRollbackFrames);

        Assert.IsFalse(Copy.BinaryObjectEquals(0, SameSlot));
        Assert.IsTrue(Copy.BinaryObjectEquals(2, SameSlot));
    }

    [Test]
    public void LaterSaves_AreInvalidatedByLoad()
    {
        Manager.SaveGameState(1, 1);
        Manager.SaveGameState(2, 2);
        Manager.LoadGameStateAtFrame(1, out _);
        Assert.IsTrue(Manager.HasSavedStateAtFrame(1));
        Assert.IsFalse(Manager.HasSavedStateAtFrame(2));
    }

    [Test]
    public void ObjectsAddedAfterTheSave_AreUnregistered()
    {
        Manager.SaveGameState(1, 1);
        BinaryThing Late = new BinaryThing();
        Manager.AddSerializable(2, Late);
        Assert.AreEqual(3, Late.SimId);

        Manager.LoadGameStateAtFrame(1, out _);
        Assert.AreEqual(-1, Late.SimId);
        Assert.AreEqual(3, Manager.DebugSerializedObjectCount());
    }

    [Test]
    public void BrokenReadState_IsReportedAndDoesNotShiftOtherObjects()
    {
        if (!EHRollbackSettings.GuardsEnabled) Assert.Ignore("Guards are only on in the editor/development builds");
        Manager = new EHGameSerializationManager();
        BrokenThing Broken = new BrokenThing();
        A = new BinaryThing() { Health = 100 };
        Manager.AddSerializable(0, Broken);
        Manager.AddSerializable(0, A);
        Manager.SaveGameState(1, 1);
        A.Health = 0;

        // The broken object reads past its own bytes into A's. The guard reports it, and A is still read from
        // its own offset.
        LogAssert.Expect(LogType.Error, new Regex("BrokenThing read .* bytes but wrote"));
        Manager.LoadGameStateAtFrame(1, out _);
        Assert.AreEqual(100, A.Health);
    }

    [Test]
    public void Save_DoesNotAllocateForBinaryObjectsOnceWarm()
    {
        Manager = new EHGameSerializationManager();
        A = new BinaryThing() { Health = 100 };
        B = new BinaryThing() { Target = A };
        B.Touched.Add(A);
        Manager.AddSerializable(0, A);
        Manager.AddSerializable(0, B);

        // Warm every slot of the ring buffer once, then save and load again
        int Tick = 0;
        for (; Tick < EHGameSerializationManager.MaxRollbackFrames * 2; ++Tick) Manager.SaveGameState(Tick, Tick);
        Manager.LoadGameStateAtFrame(Tick - 1, out _);

        Assert.That(() =>
        {
            Manager.SaveGameState(Tick, Tick);
            Manager.LoadGameStateAtFrame(Tick, out _);
        }, Is.Not.AllocatingGCMemory());
    }
}
