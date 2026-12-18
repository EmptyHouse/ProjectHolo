using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.Replay;

/// <summary>
/// Plays the replay that was saved last from the editor, until the game has a menu for it
/// </summary>
public static class EHReplayMenu
{
    private const string PlayLatestItem = "Tools/Replay/Play Latest Replay";

    [MenuItem(PlayLatestItem)]
    private static void PlayLatest()
    {
        DirectoryInfo Folder = new DirectoryInfo(EHReplayData.GetReplayFolder());
        FileInfo Latest = !Folder.Exists ? null : Folder.GetFiles("*" + EHReplayData.FileExtension)
            .OrderByDescending(File => File.LastWriteTimeUtc).FirstOrDefault();
        if (Latest == null)
        {
            Debug.LogWarning("There are no saved replays. Save one from the menu at the end of a match");
            return;
        }
        try
        {
            EHReplayGameMode.PlayReplay(EHReplayData.Load(Latest.FullName));
        }
        catch (Exception Error) when (Error is IOException || Error is InvalidDataException)
        {
            Debug.LogError($"Could not load {Latest.Name}: {Error.Message}");
        }
    }

    // Loading the match needs the game to be running
    [MenuItem(PlayLatestItem, true)]
    private static bool CanPlayLatest() => EditorApplication.isPlaying && EHGameInstance.Instance != null;
}
