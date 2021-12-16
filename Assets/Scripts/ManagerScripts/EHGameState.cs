using System.Collections.Generic;

/// <summary>
/// Imiportant information to store about the game's current state willl be stored here
/// </summary>
public class EHGameState
{
    public enum EMatchState 
    {
        PreGame, //Game Is Loading
        Intro, //Character Intros Are Playing - Player Input Matters
        GameStart, //Game Start Card
        InMatch, //Players have control of the game - Player Input Matters
        EndRound, // Round has ended
        VictoryScreen, // Victory Screen
    }
    #region const values
    public const int TotalSecondsInMatch = 60;
    public const int TicksPerSecond = 60;
    #endregion const values

    public List<EHPlayableCharacter> PlayableCharacters = new List<EHPlayableCharacter>();
    public List<EHBaseController> PlayerControllers = new List<EHBaseController>();
    public ushort TicksRemaining 
    { get
        {
            return (ushort)(TotalTicksForMatch - CurrentFrame);
        }
    }
    public ushort CurrentFrame { get; private set; }
    public ushort TotalTicksForMatch { get; private set; } = TotalSecondsInMatch * TicksPerSecond;
    public int TotalRoundsToWin { get; private set; } = 3;

    public EMatchState CurrentGameState { get; private set; } = EMatchState.EndRound;

    public virtual void Initialize()
    {

    }
    #region override methods
    public void UpdateGameState()
    {
        ++CurrentFrame;
        if (TicksRemaining <= 0)
        {

        }
    }

    #endregion override methods

    public void SetGameState(EMatchState NewGameState)
    {
        if (CurrentGameState == NewGameState)
        {
            return;
        }
        CurrentGameState = NewGameState;
    }

    public void AddPlayerController(EHBaseController PlayerController)
    {
        PlayerControllers.Add(PlayerController);
    }

    /// <summary>
    /// Returns the player controller at the specified index
    /// </summary>
    /// <param name="PlayerIndex"></param>
    /// <returns></returns>
    public EHBaseController GetPlayerControllerByIndex(int PlayerIndex)
    {
        if (PlayerIndex < 0 || PlayerIndex > PlayerControllers.Count)
        {
            return null;
        }
        return PlayerControllers[PlayerIndex];
    }
}
