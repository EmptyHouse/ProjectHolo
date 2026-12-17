using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.Replay;

/// <summary>
/// Plays the last match's replay from the editor, until the game has a menu for it
/// </summary>
public static class EHReplayMenu
{
    private const string PlayLastMatchItem = "Tools/Replay/Play Last Match";

    [MenuItem(PlayLastMatchItem)]
    private static void PlayLastMatch()
    {
        try
        {
            EHReplayGameMode.PlayReplay(EHReplayData.Load(EHReplayData.LastMatchPath));
        }
        catch (Exception Error) when (Error is IOException || Error is InvalidDataException)
        {
            Debug.LogError($"Could not load the last match's replay: {Error.Message}");
        }
    }

    // Loading the match needs the game to be running
    [MenuItem(PlayLastMatchItem, true)]
    private static bool CanPlayLastMatch() => EditorApplication.isPlaying && EHGameInstance.Instance != null;
}
