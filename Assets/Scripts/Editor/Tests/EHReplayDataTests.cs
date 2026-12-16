using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using EmptyHouseGames.ProjectHolo.Controllers;
using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.Replay;
using EButtonInput = EmptyHouseGames.ProjectHolo.Controllers.EHBaseController.EButtonInput;
using EMatchState = EHGameState.EMatchState;

/// <summary>
/// EditMode tests for the replay file: building it from a match, and saving and loading it.
/// Run them from Window > General > Test Runner > EditMode.
/// </summary>
public class EHReplayDataTests
{
    private GameObject TestObject;
    private EHGameState GameState;
    private EHMatchConfig MatchConfig;

    [SetUp]
    public void SetUp()
    {
        TestObject = new GameObject("ReplayDataTest");
        GameState = TestObject.AddComponent<EHGameState>();
        EHBaseController[] Controllers = { TestObject.AddComponent<EHBaseController>(), TestObject.AddComponent<EHBaseController>() };
        foreach (EHBaseController Controller in Controllers) GameState.AddPlayerController(Controller);
        MatchConfig = new EHMatchConfig()
        {
            WorldId = "shrine",
            PlayerConfigs = new[]
            {
                new FPlayerMatchConfig() { CharacterController = Controllers[0], PlayerId = 1, CharacterId = "kiara", ColorPalette = 2 },
                new FPlayerMatchConfig() { CharacterController = Controllers[1], PlayerId = 2, CharacterId = "gura", ColorPalette = 5 },
            },
        };
    }

    [TearDown]
    public void TearDown() => UnityEngine.Object.DestroyImmediate(TestObject);

    // Different for both players, and changes about four times a second
    private static EButtonInput InputAt(int Player, int Frame) => (EButtonInput)((Frame / 15 * 37 + Player * 91) & 0xff);

    private void PlayRound(int Frames)
    {
        GameState.ResetForRound();
        GameState.SetMatchState(EMatchState.InMatch);
        for (int i = 0; i < Frames; ++i)
        {
            for (int p = 0; p < 2; ++p)
            {
                GameState.PlayerControllers[p].AssignButtonInputAtFrame(GameState.r_CurrentFrame, InputAt(p, GameState.r_CurrentFrame));
            }
            GameState.TickGameState();
        }
        GameState.SetMatchState(EMatchState.EndRound);
    }

    private EHReplayData PlayMatch()
    {
        PlayRound(2000);
        PlayRound(3000);
        // Still queued behind the input delay when the match ended, so never played
        GameState.PlayerControllers[0].AssignButtonInputAtFrame(GameState.r_CurrentFrame, EButtonInput.All);
        return EHReplayData.CreateFromMatch(MatchConfig, GameState);
    }

    private static void AssertIsThePlayedMatch(EHReplayData Replay)
    {
        Assert.AreEqual(Application.version, Replay.GameVersion);
        Assert.AreEqual("shrine", Replay.WorldId);
        Assert.AreEqual(2, Replay.RoundsToWin);
        Assert.AreEqual(5000, Replay.FrameCount);
        Assert.AreEqual(2, Replay.Players.Count);
        Assert.AreEqual(1, Replay.Players[0].PlayerId);
        Assert.AreEqual("kiara", Replay.Players[0].CharacterId);
        Assert.AreEqual(2, Replay.Players[0].ColorPalette);
        Assert.AreEqual(2, Replay.Players[1].PlayerId);
        Assert.AreEqual("gura", Replay.Players[1].CharacterId);
        Assert.AreEqual(5, Replay.Players[1].ColorPalette);
        for (int p = 0; p < 2; ++p)
        {
            Assert.AreEqual(5000, Replay.Players[p].Inputs.Length);
            for (int i = 0; i < 5000; ++i)
            {
                if (Replay.Players[p].Inputs[i] != InputAt(p, i)) Assert.Fail($"Player {p + 1} has the wrong input on frame {i}");
            }
        }
    }

    [Test]
    public void AReplayHoldsEveryRoundOfTheMatch() => AssertIsThePlayedMatch(PlayMatch());

    [Test]
    public void SavingAndLoadingKeepsEverything()
    {
        string Folder = Path.Combine(Path.GetTempPath(), "EHReplayDataTests_" + Guid.NewGuid().ToString("N"));
        try
        {
            string FilePath = Path.Combine(Folder, "test.hreplay");
            PlayMatch().Save(FilePath);
            AssertIsThePlayedMatch(EHReplayData.Load(FilePath));
        }
        finally
        {
            if (Directory.Exists(Folder)) Directory.Delete(Folder, true);
        }
    }

    [Test]
    public void FilesStaySmall()
    {
        // 5000 frames for 2 players is 10000 inputs
        Assert.Less(PlayMatch().ToBytes().Length, 1500);
    }

    [Test]
    public void DamagedFilesAreRejected()
    {
        byte[] Bytes = PlayMatch().ToBytes();
        byte[] Changed = (byte[])Bytes.Clone();
        Changed[Bytes.Length / 2] ^= 1;
        byte[] CutOff = new byte[Bytes.Length - 20];
        Array.Copy(Bytes, CutOff, CutOff.Length);

        Assert.Throws<InvalidDataException>(() => EHReplayData.FromBytes(Changed));
        Assert.Throws<InvalidDataException>(() => EHReplayData.FromBytes(CutOff));
        Assert.Throws<InvalidDataException>(() => EHReplayData.FromBytes(new byte[0]));
        Assert.Throws<InvalidDataException>(() => EHReplayData.FromBytes(new byte[100]));
    }

    [Test]
    public void OtherFormatVersionsAreRejected()
    {
        byte[] Bytes = PlayMatch().ToBytes();
        BitConverter.GetBytes((ushort)(EHReplayData.FormatVersion + 1)).CopyTo(Bytes, sizeof(uint));
        int BodyLength = Bytes.Length - sizeof(ulong);
        BitConverter.GetBytes(EmptyHouseGames.ProjectHolo.Network.EHStateHash.Compute(Bytes, BodyLength)).CopyTo(Bytes, BodyLength);

        InvalidDataException Error = Assert.Throws<InvalidDataException>(() => EHReplayData.FromBytes(Bytes));
        StringAssert.Contains("format version", Error.Message);
    }
}
