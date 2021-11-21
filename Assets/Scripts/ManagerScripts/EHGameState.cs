using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Imiportant information to store about the game's current state willl be stored here
/// </summary>
public class EHGameState
{
    public enum EGameState 
    {
        PreGame, //Game Is Loading
        Intro, //Character Intros Are Playing - Player Input Matters
        GameStart, //Game Start Card
        InMatch, //Players have control of the game - Player Input Matters
        EndRound, // Round has ended
        VictoryScreen, // Victory Screen
    }
    #region const values
    public const int TOTAL_SECONDS_IN_MATCH = 60;
    #endregion const values

    public List<EHPlayableCharacter> PlayableCharacters = new List<EHPlayableCharacter>();
    public List<EHPlayerController> PlayerControllers = new List<EHPlayerController>();
    public int TicksRemaining = TOTAL_SECONDS_IN_MATCH * 60;
    public EGameState CurrentGameState = EGameState.PreGame;

    public void Initialize()
    {

    }
    #region override methods
    public void UpdateGameState()
    {
        --TicksRemaining;
        if (TicksRemaining <= 0)
        {

        }
    }

    #endregion override methods
    public void SetGameState(EGameState NewGameState)
    {
        if (CurrentGameState == NewGameState)
        {
            return;
        }
        CurrentGameState = NewGameState;
    }
}
