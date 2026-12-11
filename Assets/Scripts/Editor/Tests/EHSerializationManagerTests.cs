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
/// EditMode tests for EHGameSerializationManager: saving, loading and comparing state (Docs/RollbackStateSaving.md).
/// </summary>
public class EHSerializationManagerTests
{
    /// <summary>
    /// A serializable with a reference and a list of references to other serializables
    /// </summary>
    private class Thing : ISerializable
    {
        public int SimId { get; set; } = -1;
        public int Health;
        public FVector2 Velocity;
        public Thing Target;
        public readonly List<Thing> Touched = new List<Thing>(4);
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
            Target = Reader.ReadRef<Thing>();
            Reader.ReadRefListInto(Touched);
            OnHit = Reader.ReadEvent<Action>();
        }
    }

    /// <summary>
    /// A second kind of serializable, registered between the others
    /// </summary>
    private class OtherThing : ISerializable
    {
        public int SimId { get; set; } = -1;
        public int Value;

        public void WriteState(EHStateWriter Writer) => Writer.Write(Value, nameof(Value));
        public void ReadState(EHStateReader Reader) => Value = Reader.ReadInt();
    }

    /// <summary>
    /// Writes one value fewer than it reads, to check the error is reported by name
    /// </summary>
    private class BrokenThing : ISerializable
    {
        public int SimId { get; set; } = -1;
        public void WriteState(EHStateWriter Writer) => Writer.Write(1);
        public void ReadState(EHStateReader Reader) { Reader.ReadInt(); Reader.ReadInt(); }
    }

    private EHGameSerializationManager Manager;
    private Thing A, B;
    private OtherThing Other;

    [SetUp]
    public void SetUp()
    {
        Manager = new EHGameSerializationManager();
        A = new Thing() { Health = 100 };
        Other = new OtherThing() { Value = 7 };
        B = new Thing() { Health = 50 };
        Manager.AddSerializable(0, A);
        Manager.AddSerializable(0, Other);
        Manager.AddSerializable(0, B);
    }

    [Test]
    public void Register_GivesSimIdsInOrder()
    {
        Assert.AreEqual(0, A.SimId);
        Assert.AreEqual(1, Other.SimId);
        Assert.AreEqual(2, B.SimId);
        Assert.AreSame(B, Manager.ResolveSimId(2));
        Assert.IsNull(Manager.ResolveSimId(3));
        Assert.IsNull(Manager.ResolveSimId(-1));
    }

    [Test]
    public void SaveAndLoad_RestoresEveryObject()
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
        Other.Value = 99;
        List<Thing> LiveList = A.Touched;

        Assert.IsTrue(Manager.LoadGameStateAtFrame(10, out int SavedTick));
        Assert.AreEqual(10, SavedTick);
        Assert.AreEqual(100, A.Health);
        Assert.AreEqual(1f, A.Velocity.X);
        Assert.AreSame(B, A.Target);
        Assert.AreSame(LiveList, A.Touched, "lists are refilled, not replaced");
        CollectionAssert.AreEqual(new[] { B }, A.Touched);
        Assert.AreEqual(50, B.Health);
        Assert.AreEqual(7, Other.Value);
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
            Other.Value = -i;
            Assert.IsTrue(Manager.LoadGameStateAtFrame(3, out _));
            Assert.AreEqual(100, A.Health);
            Assert.AreEqual(7, Other.Value);
        }
    }

    [Test]
    public void Checksum_FollowsState()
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

        Assert.IsTrue(Before.ObjectEquals(2, After));
        Assert.IsFalse(Before.ObjectEquals(0, After));
        Assert.AreEqual("Velocity", Before.DescribeDifference(0, After));
        Assert.AreNotEqual(Before.ObjectChecksum(0), After.ObjectChecksum(0));
        Assert.AreEqual(Before.ObjectChecksum(2), After.ObjectChecksum(2));
    }

    [Test]
    public void Difference_ReportsListThatChangedSize()
    {
        EHStateSnapshot Before = Manager.CaptureCurrentState();
        A.Touched.Add(B);
        EHStateSnapshot After = Manager.CaptureCurrentState();
        StringAssert.StartsWith("Touched", Before.DescribeDifference(0, After));
    }

    [Test]
    public void CloneForDebug_IsNotChangedByLaterSaves()
    {
        Manager.SaveGameState(5, 5);
        EHStateSnapshot Copy = Manager.PeekSavedStateAtFrame(5).CloneForDebug();
        A.Health = 0;
        Manager.SaveGameState(5 + EHGameSerializationManager.MaxRollbackFrames, 5 + EHGameSerializationManager.MaxRollbackFrames);
        EHStateSnapshot SameSlot = Manager.PeekSavedStateAtFrame(5 + EHGameSerializationManager.MaxRollbackFrames);

        Assert.IsFalse(Copy.ObjectEquals(0, SameSlot));
        Assert.IsTrue(Copy.ObjectEquals(2, SameSlot));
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
        Thing Late = new Thing();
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
        A = new Thing() { Health = 100 };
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
    public void Save_DoesNotAllocateOnceWarm()
    {
        Manager = new EHGameSerializationManager();
        A = new Thing() { Health = 100 };
        B = new Thing() { Target = A };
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
