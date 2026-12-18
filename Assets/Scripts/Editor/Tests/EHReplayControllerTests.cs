using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using EmptyHouseGames.ProjectHolo.Controllers;
using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.Replay;
using EButtonInput = EmptyHouseGames.ProjectHolo.Controllers.EHBaseController.EButtonInput;
using EMatchState = EHGameState.EMatchState;

/// <summary>
/// EditMode tests for the controller that plays back a replay.
/// Run them from Window > General > Test Runner > EditMode.
/// </summary>
public class EHReplayControllerTests
{
    private static readonly FieldInfo InstanceField =
        typeof(EHGameInstance).GetField("instance", BindingFlags.Static | BindingFlags.NonPublic);
    private readonly List<GameObject> TestObjects = new List<GameObject>();
    private object PreviousInstance;

    // Controllers read the current frame from the game instance, so the tests need one. It is never initialized
    [SetUp]
    public void SetUp()
    {
        PreviousInstance = InstanceField.GetValue(null);
        InstanceField.SetValue(null, NewObject<EHGameInstance>());
    }

    [TearDown]
    public void TearDown()
    {
        InstanceField.SetValue(null, PreviousInstance);
        foreach (GameObject TestObject in TestObjects) UnityEngine.Object.DestroyImmediate(TestObject);
        TestObjects.Clear();
    }

    private T NewObject<T>() where T : Component
    {
        GameObject TestObject = new GameObject(typeof(T).Name);
        TestObjects.Add(TestObject);
        return TestObject.AddComponent<T>();
    }

    private static EButtonInput DeviceInputAt(int Frame) => (EButtonInput)((Frame / 7 * 53) & 0xff);

    /// <summary>
    /// Plays two rounds with a countdown and a KO, in the order EHLocalGameMode does it
    /// </summary>
    /// <param name="UpdateInputs">Called where the game mode reads the controller's inputs</param>
    /// <returns>Every button event the character would have received</returns>
    private List<string> PlayMatch(EHBaseController Controller, Action<int> UpdateInputs, out EHGameState GameState)
    {
        EHGameState State = NewObject<EHGameState>();
        typeof(EHGameInstance).GetProperty(nameof(EHGameInstance.GameState)).SetValue(EHGameInstance.Instance, State);
        State.AddPlayerController(Controller);
        List<string> Events = new List<string>();
        Controller.OnButtonPressedEvent = Input => Events.Add($"{State.r_CurrentFrame} pressed {Input}");
        Controller.OnButtonReleasedEvent = Input => Events.Add($"{State.r_CurrentFrame} released {Input}");

        for (int Round = 0; Round < 2; ++Round)
        {
            State.SetMatchState(EMatchState.EndRoundTransition);
            for (int i = 0; i < 30; ++i) Controller.Tick();
            State.ResetForRound();
            State.SetMatchState(EMatchState.RoundStart);
            for (int i = 0; i < 500; ++i)
            {
                if (i == 145) State.SetMatchState(EMatchState.InMatch);
                UpdateInputs(State.r_CurrentFrame);
                Controller.Tick();
                if (i == 499) State.SetMatchState(EMatchState.EndRound);
                State.TickGameState();
            }
            State.AdvanceFrame();
        }
        GameState = State;
        return Events;
    }

    private static EHReplayData CreateReplay(EHBaseController Controller, EHGameState GameState)
    {
        EHMatchConfig MatchConfig = new EHMatchConfig()
        {
            WorldId = "shrine",
            PlayerConfigs = new[] { new FPlayerMatchConfig() { CharacterController = Controller, PlayerId = 1, CharacterId = "kiara" } },
        };
        return EHReplayData.FromBytes(EHReplayData.CreateFromMatch(MatchConfig, GameState).ToBytes());
    }

    [Test]
    public void AReplaySendsTheSameButtonEventsAsTheMatch()
    {
        EHBaseController Player = NewObject<EHBaseController>();
        List<string> PlayedEvents = PlayMatch(Player, Frame => Player.AssignTrueButtonInputAtFrame(Frame, DeviceInputAt(Frame)), out EHGameState PlayedState);

        EHReplayController ReplayController = NewObject<EHReplayController>();
        ReplayController.LoadInputs(CreateReplay(Player, PlayedState).Players[0]);
        List<string> ReplayedEvents = PlayMatch(ReplayController, Frame => ReplayController.TickInput(), out EHGameState ReplayedState);

        Assert.AreEqual(1000, PlayedState.r_CurrentFrame);
        Assert.AreEqual(1000, ReplayedState.r_CurrentFrame);
        Assert.Greater(PlayedEvents.Count, 200);
        CollectionAssert.AreEqual(PlayedEvents, ReplayedEvents);
    }

    [Test]
    public void LoadingInputsReplacesWhatWasThere()
    {
        EHReplayController Controller = NewObject<EHReplayController>();
        Controller.LoadInputs(new EHReplayPlayer() { Inputs = new[] { EButtonInput.Left, EButtonInput.Right, EButtonInput.Heavy } });
        Controller.LoadInputs(new EHReplayPlayer() { Inputs = new[] { EButtonInput.Down } });

        Assert.AreEqual(EButtonInput.Down, Controller.GetButtonInputAtFrame(0));
        Assert.AreEqual(EButtonInput.None, Controller.GetButtonInputAtFrame(1));
        Assert.AreEqual(EButtonInput.None, Controller.GetButtonInputAtFrame(2));
    }

    [Test]
    public void ThePrefabHasTheReplayController()
    {
        GameObject Prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Controllers/ReplayController.prefab");
        Assert.IsNotNull(Prefab);
        Assert.IsNotNull(Prefab.GetComponent<EHReplayController>());
    }
}
