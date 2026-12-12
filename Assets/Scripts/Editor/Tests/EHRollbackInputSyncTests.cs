using System;
using System.Collections.Generic;
using NUnit.Framework;
using EmptyHouseGames.ProjectHolo.Network;

/// <summary>
/// Plays whole matches between two fake players over a bad connection, and checks that both end up with the same match.
/// FakePlayer follows the same steps as EHNetworkedGameMode_DelayBased, with a tiny game in place of the real one.
/// </summary>
public class EHRollbackInputSyncTests
{
    private const int InputDelay = 3;

    private struct FFakeState
    {
        public int Frame;
        public uint Hash;
        public int Health1;
        public int Health2;

        // Returns true if the round is over. Any difference in the inputs changes Hash forever
        public bool Step(byte Input1, byte Input2)
        {
            Hash = (Hash ^ Input1) * 16777619u;
            Hash = (Hash ^ Input2) * 16777619u;
            Hash ^= Hash >> 13;
            if ((Hash & 31) == 1) --Health1;
            if ((Hash & 31) == 2) --Health2;
            ++Frame;
            return Health1 <= 0 || Health2 <= 0 || Frame >= 600;
        }

        public void StartRound()
        {
            Frame = 0;
            Health1 = Health2 = 5;
        }
    }

    private class FakeNetwork
    {
        public int Delay;
        public int Jitter;
        public double Loss;
        public Random Random;
        private readonly List<(int Time, FInputPacket Packet)> Waiting = new List<(int, FInputPacket)>();

        public void Send(int Time, FInputPacket Packet)
        {
            if (Random.NextDouble() < Loss) return;
            int Copies = Random.Next(20) == 0 ? 2 : 1;
            for (int i = 0; i < Copies; ++i) Waiting.Add((Time + Delay + Random.Next(Jitter + 1), Packet));
        }

        public void Deliver(int Time, Action<FInputPacket> Receive)
        {
            for (int i = 0; i < Waiting.Count;)
            {
                if (Waiting[i].Time > Time) { ++i; continue; }
                FInputPacket Packet = Waiting[i].Packet;
                Waiting.RemoveAt(i);
                Receive(Packet);
            }
        }
    }

    private class FakePlayer
    {
        public readonly EHRollbackInputSync Sync = new EHRollbackInputSync(InputDelay);
        public readonly List<string> RoundResults = new List<string>();
        public int Rollbacks;
        public int LongestRollback;
        public int FramesWaited;
        private readonly Dictionary<int, FFakeState> Saves = new Dictionary<int, FFakeState>();
        private readonly bool IsPlayer1;
        private readonly Random Buttons;
        private byte Held;
        private FFakeState State;
        private bool InMatch = true;
        private int BreakTicks;

        public FakePlayer(bool IsPlayer1, int Seed)
        {
            this.IsPlayer1 = IsPlayer1;
            Buttons = new Random(Seed);
            State.StartRound();
        }

        public void Receive(FInputPacket Packet) => Sync.ReceivePacket(Packet, InMatch ? State.Frame : 0);

        public void Update(Action<FInputPacket> Send)
        {
            if (!InMatch)
            {
                if (BreakTicks % 5 == 0) Send(Sync.BuildPacket());
                if (--BreakTicks > 0) return;
                State.StartRound();
                Saves.Clear();
                InMatch = true;
                return;
            }

            int Wrong = Sync.TakeRollbackFrame();
            if (Wrong >= 0 && Wrong < State.Frame)
            {
                int Ticks = State.Frame - Wrong;
                ++Rollbacks;
                LongestRollback = Math.Max(LongestRollback, Ticks);
                State = Saves[Wrong];
                for (int i = 0; i < Ticks && InMatch; ++i)
                {
                    if (!SimulateFrame()) break;
                }
                if (!InMatch) return;
            }

            if (Buttons.Next(6) == 0) Held = (byte)Buttons.Next(256);
            if (Sync.NeedsLocalInput(State.Frame)) Sync.AddLocalInput(Held);
            Send(Sync.BuildPacket());
            if (!Sync.CanSimulateFrame(State.Frame)) { ++FramesWaited; return; }
            if (Sync.ShouldWaitForTimeSync()) return;
            SimulateFrame();
        }

        // Returns false if the frame was undone, because it would have ended the round on a guess
        private bool SimulateFrame()
        {
            int Frame = State.Frame;
            Saves[Frame] = State;
            byte Local = Sync.GetLocalInputForFrame(Frame);
            byte Remote = Sync.GetRemoteInputForFrame(Frame);
            if (!State.Step(IsPlayer1 ? Local : Remote, IsPlayer1 ? Remote : Local)) return true;
            if (!Sync.IsFrameConfirmed(Frame))
            {
                State = Saves[Frame];
                Sync.HoldUntilConfirmed(Frame);
                return false;
            }
            RoundResults.Add($"frame {Frame} hash {State.Hash} offset {Sync.RoundOffset}");
            Sync.EndRound(Frame);
            InMatch = false;
            BreakTicks = 30;
            return true;
        }
    }

    // Delay is one way, in frames
    [TestCase(0, 0, 0.0, 0)]
    [TestCase(3, 0, 0.0, 0)]
    [TestCase(3, 3, 0.1, 5)]
    [TestCase(6, 4, 0.2, 20)]
    [TestCase(10, 6, 0.3, 90)]
    [TestCase(20, 10, 0.5, 200)]
    public void BothPlayersGetTheSameMatch(int Delay, int Jitter, double Loss, int StartDifference)
    {
        for (int Seed = 0; Seed < 25; ++Seed)
        {
            Random Random = new Random(Seed);
            FakeNetwork To1 = new FakeNetwork() { Delay = Delay, Jitter = Jitter, Loss = Loss, Random = Random };
            FakeNetwork To2 = new FakeNetwork() { Delay = Delay, Jitter = Jitter, Loss = Loss, Random = Random };
            FakePlayer Player1 = new FakePlayer(true, Seed * 2 + 1000);
            FakePlayer Player2 = new FakePlayer(false, Seed * 2 + 1001);

            const int Rounds = 4;
            int Time = 0;
            while ((Player1.RoundResults.Count < Rounds || Player2.RoundResults.Count < Rounds) && Time < 100000)
            {
                To1.Deliver(Time, Player1.Receive);
                To2.Deliver(Time, Player2.Receive);
                Player1.Update(Packet => To2.Send(Time, Packet));
                if (Time >= StartDifference) Player2.Update(Packet => To1.Send(Time, Packet));
                ++Time;
            }

            string Label = $"seed {Seed}, stopped at {Time}";
            Assert.That(Player1.RoundResults.Count, Is.GreaterThanOrEqualTo(Rounds), Label);
            Assert.That(Player2.RoundResults.Count, Is.GreaterThanOrEqualTo(Rounds), Label);
            for (int i = 0; i < Rounds; ++i)
            {
                Assert.That(Player2.RoundResults[i], Is.EqualTo(Player1.RoundResults[i]), $"{Label}, round {i}");
            }
            int MaxRollback = EHRollbackInputSync.MaxPredictionFrames + 1;
            Assert.That(Player1.LongestRollback, Is.LessThanOrEqualTo(MaxRollback), Label);
            Assert.That(Player2.LongestRollback, Is.LessThanOrEqualTo(MaxRollback), Label);
            if (Seed == 0)
            {
                TestContext.WriteLine($"Rollbacks {Player1.Rollbacks}/{Player2.Rollbacks}, longest " +
                                      $"{Player1.LongestRollback}/{Player2.LongestRollback}, frames waited " +
                                      $"{Player1.FramesWaited}/{Player2.FramesWaited} of {Time}");
            }
        }
    }

    [Test]
    public void WaitsOnlyAfterTheGuessLimit()
    {
        EHRollbackInputSync Sync = new EHRollbackInputSync(InputDelay);
        int Limit = InputDelay + EHRollbackInputSync.MaxPredictionFrames;
        for (int Frame = 0; Frame < Limit; ++Frame) Assert.That(Sync.CanSimulateFrame(Frame), Is.True);
        Assert.That(Sync.CanSimulateFrame(Limit), Is.False);
    }
}
