using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo.Controllers;
using UnityEngine;
using EmptyHouseGames.ProjectHolo.Network;
using UnityEngine.Events;

/// <summary>
/// Important information to store about the game's current state will be stored here
/// </summary>
public class EHGameState : MonoBehaviour, ISerializable
{
    /// <summary>
    /// Rollback id, set by EHGameSerializationManager when this is registered (its index in the registration list).
    /// Saved state refers to this object by this id. -1 while not registered.
    /// </summary>
    public int SimId { get; set; } = -1;

    public UnityAction<EMatchState, EMatchState> OnCurrentGameStateChanged; // always assigned at start of match. not needed for serialization
    public UnityAction OnResetRound;
    
    private class EHGameStateStateHolder
    {
        // Counts the frames of every round, countdown included, and never resets during a match. Controllers store
        // their inputs by this frame, so their history covers the whole match
        public int CurrentFrame;
        // The value of CurrentFrame on the first frame of the current round, which is where its countdown begins
        public int RoundStartFrame;
        // The value of CurrentFrame on the first frame the players can act in the current round
        public int FightStartFrame;
        // Counts every call to TickGameFrame and never resets during a match (unlike CurrentFrame, which only
        // advances while a round is running). Used by rollback to tell which objects were created after a save.
        public int SimulationTick;
        public int CurrentMatchRound;
        
        // The current game state
        public EMatchState MatchState;
    }
    
    public enum EMatchState 
    {
        PreGame, //Game Is Loading
        Intro, //Character Intros Are Playing - player input is only needed as an event to skip intros
        RoundStart, //Game Start Card. Players can already input, but their characters can not act until InMatch
        InMatch, //Players have control of the game - Player Input Matters
        GamePaused, // Should only be allowed to transition to this state if players are in a local match
        EndRound, // Round has ended
        EndRoundTransition, //
        EndMatch,
        EndWinPose, // Characters will perform their win pose at the end of a match victory
        EndMatchTransition,
        VictoryScreen, // The end of match menu is open (EHEndMatchScene)
    }
    #region const values
    public const int TotalSecondsInMatch = 99;
    public const int TicksPerSecond = 60;
    public const ushort TotalTicksForMatch = TotalSecondsInMatch * TicksPerSecond;
    #endregion const values

    private EHGameStateStateHolder gameStateHolder = new EHGameStateStateHolder();
    public List<EHBaseController> PlayerControllers { get; set; } = new List<EHBaseController>();
    public virtual int TicksRemaining => (TotalTicksForMatch - (r_CurrentFrame - r_FightStartFrame));
    
    public int r_CurrentFrame 
    { 
        get => gameStateHolder.CurrentFrame;
        private set => gameStateHolder.CurrentFrame = value; 
    }

    public int r_RoundStartFrame
    {
        get => gameStateHolder.RoundStartFrame;
        private set => gameStateHolder.RoundStartFrame = value;
    }

    public int r_FightStartFrame
    {
        get => gameStateHolder.FightStartFrame;
        private set => gameStateHolder.FightStartFrame = value;
    }

    /// <summary>
    /// True during the countdown and the fight. Frames are counted and players can input, but see AreCharactersHeld
    /// </summary>
    public bool IsRoundRunning() => r_MatchState == EMatchState.RoundStart || r_MatchState == EMatchState.InMatch;

    /// <summary>
    /// True during the countdown: inputs are read and buffered, but characters can not act on them yet
    /// </summary>
    public bool AreCharactersHeld() => r_MatchState == EMatchState.RoundStart;

    /// <summary>
    /// How many frames into the current round we are, countdown included
    /// </summary>
    public int GetRoundFrame() => r_CurrentFrame - r_RoundStartFrame;
    
    public int r_SimulationTick
    {
        get => gameStateHolder.SimulationTick;
        private set => gameStateHolder.SimulationTick = value;
    }

    public int TotalRoundsToWin { get; private set; } = 2;

    public int r_CurrentMatchRound
    {
        get => gameStateHolder.CurrentMatchRound;
        private set => gameStateHolder.CurrentMatchRound = value;
    }
    public EMatchState r_MatchState 
    {
        get => gameStateHolder.MatchState; 
        private set => gameStateHolder.MatchState = value;  
    }

    public virtual void InitializeGameState()
    {
    }

    /// <summary>
    /// Called once at the start of every game mode tick, in every match state.
    /// </summary>
    public void AdvanceSimulationTick()
    {
        ++r_SimulationTick;
    }

    #region override methods
    public void TickGameState()
    {
        if (IsRoundRunning())
        {
            AdvanceFrame();
        }
    }

    /// <summary>
    /// Moves on to the next frame. TickGameState does this, except on the frame a KO ends the round: the match
    /// state has already changed by then, so the game mode calls this to count that frame too
    /// </summary>
    public void AdvanceFrame()
    {
        ++r_CurrentFrame;
        // The fight starts on the first frame after the countdown
        if (r_MatchState == EMatchState.RoundStart) r_FightStartFrame = r_CurrentFrame;
    }

    public void WriteState(EHStateWriter Writer)
    {
        Writer.Write(gameStateHolder.CurrentFrame, "CurrentFrame");
        Writer.Write(gameStateHolder.RoundStartFrame, "RoundStartFrame");
        Writer.Write(gameStateHolder.FightStartFrame, "FightStartFrame");
        Writer.Write(gameStateHolder.SimulationTick, "SimulationTick");
        Writer.Write(gameStateHolder.CurrentMatchRound, "CurrentMatchRound");
        Writer.Write((int)gameStateHolder.MatchState, "MatchState");
        // Projectiles subscribe when they are created, which can be during a match
        Writer.WriteEvent(OnResetRound, "OnResetRound");
    }

    public void ReadState(EHStateReader Reader)
    {
        gameStateHolder.CurrentFrame = Reader.ReadInt();
        gameStateHolder.RoundStartFrame = Reader.ReadInt();
        gameStateHolder.FightStartFrame = Reader.ReadInt();
        gameStateHolder.SimulationTick = Reader.ReadInt();
        gameStateHolder.CurrentMatchRound = Reader.ReadInt();
        gameStateHolder.MatchState = (EMatchState)Reader.ReadInt();
        OnResetRound = Reader.ReadEvent<UnityAction>();
    }
    #endregion override methods

    // Set a new game state. will send an event to notify that the state has changed
    public void SetMatchState(EMatchState NewGameState)
    {
        if (r_MatchState == NewGameState)
        {
            return;
        }

        EMatchState OldMatchState = r_MatchState;
        r_MatchState = NewGameState;
        OnCurrentGameStateChanged?.Invoke(NewGameState, OldMatchState);
    }

    public virtual void AddPlayerController(EHBaseController PlayerController)
    {
        PlayerControllers.Add(PlayerController);
        PlayerController.PlayerNum = (byte)PlayerControllers.Count;
    }

    /// <summary>
    /// Returns the player controller at the specified index
    /// </summary>
    /// <param name="PlayerIndex"></param>
    /// <returns></returns>
    public EHBaseController GetPlayerControllerByIndex(int PlayerIndex)
    {
        if (PlayerIndex < 0 || PlayerIndex >= PlayerControllers.Count)
        {
            return null;
        }
        return PlayerControllers[PlayerIndex];
    }

    // Returns the opponent's controller of the player index passed in. i.e. if Index 0 is passed in it should return the player controller at index 1
    public EHBaseController GetOpponentController(EHBaseController Controller)
    {
        if (PlayerControllers.Count == 0)
        {
            Debug.LogWarning("Controller list has not been initialized yet. You can not retrieve controllers at this point.");
            return null;
        }
        
        foreach (EHBaseController OtherController in PlayerControllers)
        {
            if (OtherController != Controller)
            {
                return OtherController;
            }
        }
        return null;
    }

    public void IncrementTotalRounds()
    {
        r_CurrentMatchRound++;
        r_CurrentMatchRound = Mathf.Clamp(r_CurrentMatchRound, 0, 99);
    }

    public void ResetForRound()
    {
        r_RoundStartFrame = r_CurrentFrame;
        r_FightStartFrame = r_CurrentFrame;
        OnResetRound?.Invoke();
    }

    public int GetWinner()
    {
        bool FoundWinner = false;
        int Winner = 0;
        for (int i = 0; i < PlayerControllers.Count; ++i)
        {
            if (PlayerControllers[i].PlayerState.r_RoundsWon >= TotalRoundsToWin)
            {
                if (FoundWinner)
                {
                    return -1;
                }
                Winner = i;
                FoundWinner = true;
            }
        }

        return Winner;
    }
}
