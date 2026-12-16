using NUnit.Framework;
using UnityEngine;
using EmptyHouseGames.ProjectHolo.Controllers;
using EmptyHouseGames.ProjectHolo.Network;
using EButtonInput = EmptyHouseGames.ProjectHolo.Controllers.EHBaseController.EButtonInput;
using EMatchState = EHGameState.EMatchState;

/// <summary>
/// EditMode tests for the input history covering the whole match instead of one round.
/// Run them from Window > General > Test Runner > EditMode.
/// </summary>
public class EHContinuousInputHistoryTests
{
    private GameObject TestObject;
    private EHGameState GameState;
    private EHBaseController Controller;

    [SetUp]
    public void SetUp()
    {
        TestObject = new GameObject("InputHistoryTest");
        GameState = TestObject.AddComponent<EHGameState>();
        Controller = TestObject.AddComponent<EHBaseController>();
        GameState.AddPlayerController(Controller);
        GameState.SetMatchState(EMatchState.InMatch);
    }

    [TearDown]
    public void TearDown() => Object.DestroyImmediate(TestObject);

    // The same calls EHLocalGameMode makes, with an input queued behind the input delay every frame
    private void PlayFrames(int Count, EButtonInput Input)
    {
        for (int i = 0; i < Count; ++i)
        {
            Controller.AssignTrueButtonInputAtFrame(GameState.r_CurrentFrame, Input);
            GameState.TickGameState();
        }
    }

    private void PlayKOFrame(EButtonInput Input)
    {
        Controller.AssignTrueButtonInputAtFrame(GameState.r_CurrentFrame, Input);
        GameState.SetMatchState(EMatchState.EndRound);
        GameState.TickGameState();
        GameState.AdvanceFrame();
    }

    // Up to the first frame of the countdown
    private void StartNextRound()
    {
        GameState.SetMatchState(EMatchState.EndRoundTransition);
        for (int i = 0; i < 60; ++i) GameState.TickGameState();
        GameState.ResetForRound();
        GameState.SetMatchState(EMatchState.RoundStart);
    }

    [Test]
    public void NextRoundStartsOnTheFrameAfterTheKO()
    {
        PlayFrames(1100, EButtonInput.Left);
        PlayKOFrame(EButtonInput.Left);
        StartNextRound();

        Assert.AreEqual(1101, GameState.r_CurrentFrame);
        Assert.AreEqual(1101, GameState.r_RoundStartFrame);
        Assert.AreEqual(0, GameState.GetRoundFrame());
        Assert.AreEqual(EHGameState.TotalTicksForMatch, GameState.TicksRemaining);
    }

    [Test]
    public void EarlierRoundsStayInTheHistory()
    {
        int Delay = EHBaseController.InputButtonDelay;
        PlayFrames(1100, EButtonInput.Left);
        PlayKOFrame(EButtonInput.Left);
        StartNextRound();
        PlayFrames(500, EButtonInput.Right);

        for (int i = Delay; i <= 1100; ++i) Assert.AreEqual(EButtonInput.Left, Controller.GetButtonInputAtFrame(i), $"Frame {i}");
        for (int i = 1101 + Delay; i <= 1600; ++i) Assert.AreEqual(EButtonInput.Right, Controller.GetButtonInputAtFrame(i), $"Frame {i}");
    }

    [Test]
    public void TheCountdownRecordsInputsWithoutUsingUpTheTimer()
    {
        PlayFrames(1100, EButtonInput.Left);
        PlayKOFrame(EButtonInput.Left);
        StartNextRound();
        PlayFrames(145, EButtonInput.Right);

        Assert.IsTrue(GameState.AreCharactersHeld());
        Assert.AreEqual(EHGameState.TotalTicksForMatch, GameState.TicksRemaining);
        GameState.SetMatchState(EMatchState.InMatch);
        Assert.IsFalse(GameState.AreCharactersHeld());
        Assert.AreEqual(1246, GameState.r_CurrentFrame);
        Assert.AreEqual(1246, GameState.r_FightStartFrame);
        Assert.AreEqual(EButtonInput.Right, Controller.GetButtonInputAtFrame(1245));

        PlayFrames(60, EButtonInput.None);
        Assert.AreEqual(EHGameState.TotalTicksForMatch - 60, GameState.TicksRemaining);
    }

    [Test]
    public void InputsQueuedWhenTheRoundEndedLandInTheCountdown()
    {
        EButtonInput Dash = EButtonInput.Medium | EButtonInput.Heavy;
        PlayFrames(100, Dash);
        PlayKOFrame(Dash);
        StartNextRound();
        int Start = GameState.r_RoundStartFrame;
        PlayFrames(145, EButtonInput.None);

        int Delay = EHBaseController.InputButtonDelay;
        for (int i = 0; i < Delay; ++i) Assert.AreEqual(Dash, Controller.GetButtonInputAtFrame(Start + i), $"Frame +{i}");
        for (int i = Delay; i < 145 + Delay; ++i) Assert.AreEqual(EButtonInput.None, Controller.GetButtonInputAtFrame(Start + i), $"Frame +{i}");
    }

    [Test]
    public void PausingKeepsQueuedInputs()
    {
        PlayFrames(100, EButtonInput.Down);
        GameState.SetMatchState(EMatchState.GamePaused);
        GameState.TickGameState();
        GameState.SetMatchState(EMatchState.InMatch);

        Assert.AreEqual(100, GameState.r_CurrentFrame);
        Assert.AreEqual(EButtonInput.Down, Controller.GetButtonInputAtFrame(GameState.r_CurrentFrame));
    }

    [Test]
    public void ALongestPossibleMatchFitsInTheHistory()
    {
        int Delay = EHBaseController.InputButtonDelay;
        PlayFrames(3 * (EHGameState.TotalTicksForMatch + 145), EButtonInput.Up);
        for (int i = Delay; i < GameState.r_CurrentFrame; ++i)
        {
            if (Controller.GetButtonInputAtFrame(i) != EButtonInput.Up) Assert.Fail($"Frame {i} was lost");
        }
        for (int i = 0; i < Delay; ++i) Assert.AreEqual(EButtonInput.None, Controller.GetButtonInputAtFrame(i));
    }

    [Test]
    public void RoundStartIsRestoredByARollback()
    {
        PlayFrames(50, EButtonInput.None);
        PlayKOFrame(EButtonInput.None);
        StartNextRound();
        PlayFrames(10, EButtonInput.None);
        EHStateWriter Writer = new EHStateWriter();
        Writer.Begin(new byte[256]);
        GameState.WriteState(Writer);

        PlayKOFrame(EButtonInput.None);
        StartNextRound();
        EHStateReader Reader = new EHStateReader();
        Reader.Begin(Writer.Buffer, Writer.Position, null);
        GameState.ReadState(Reader);

        Assert.AreEqual(61, GameState.r_CurrentFrame);
        Assert.AreEqual(51, GameState.r_RoundStartFrame);
        Assert.AreEqual(61, GameState.r_FightStartFrame);
    }
}
