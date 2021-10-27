using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Imiportant information to store about the game's current state willl be stored here
/// </summary>
public class EHGameState : ITickable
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

    public const int TOTAL_SECONDS_IN_MATCH = 60;
    public List<EHPlayableCharacter> PlayableCharacters = new List<EHPlayableCharacter>();
    public List<EHPlayerController> PlayerControllers = new List<EHPlayerController>();
    public int TicksRemaining = TOTAL_SECONDS_IN_MATCH * 60;
    public EGameState CurrentGameState = EGameState.PreGame;

    public void Initialize()
    {

    }

    public void Tick()
    {
        --TicksRemaining;
        if (TicksRemaining <= 0)
        {

        }
    }

    public void SetGameState(EGameState NewGameState)
    {
        if (CurrentGameState == NewGameState)
        {
            return;
        }
        CurrentGameState = NewGameState;
    }
}
