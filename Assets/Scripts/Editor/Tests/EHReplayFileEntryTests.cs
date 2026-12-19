using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using EmptyHouseGames.ProjectHolo.Replay;
using EButtonInput = EmptyHouseGames.ProjectHolo.Controllers.EHBaseController.EButtonInput;

/// <summary>
/// EditMode tests for reading the replay folder for the replay list
/// </summary>
public class EHReplayFileEntryTests
{
    private string Folder;

    [SetUp]
    public void SetUp()
    {
        Folder = Path.Combine(Path.GetTempPath(), "EHReplayFileEntryTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Folder);
    }

    [TearDown]
    public void TearDown() => Directory.Delete(Folder, true);

    private string SaveReplay(string FileName, string GameVersion = "1.0.0")
    {
        EHReplayData Replay = new EHReplayData() { GameVersion = GameVersion, WorldId = "shrine", RoundsToWin = 2, FrameCount = 3 };
        Replay.Players.Add(new EHReplayPlayer() { PlayerId = 1, CharacterId = "gura", Inputs = new EButtonInput[3] });
        string FilePath = Path.Combine(Folder, FileName);
        Replay.Save(FilePath);
        return FilePath;
    }

    [Test]
    public void LoadFolder_ListsNewestFirst()
    {
        SaveReplay("20240101_120000_gura.hreplay");
        SaveReplay("20240301_090000_gura.hreplay");
        SaveReplay("20240201_235959_gura.hreplay");

        List<EHReplayFileEntry> Entries = EHReplayFileEntry.LoadFolder(Folder);

        Assert.AreEqual(3, Entries.Count);
        Assert.AreEqual("20240301_090000_gura", Entries[0].GetFileName());
        Assert.AreEqual("20240201_235959_gura", Entries[1].GetFileName());
        Assert.AreEqual("20240101_120000_gura", Entries[2].GetFileName());
        Assert.AreEqual(new DateTime(2024, 2, 1, 23, 59, 59), Entries[1].RecordedTime);
    }

    [Test]
    public void LoadFolder_KeepsFilesThatCantBeRead()
    {
        SaveReplay("20240101_120000_gura.hreplay");
        string Broken = Path.Combine(Folder, "Broken.hreplay");
        File.WriteAllBytes(Broken, new byte[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14 });
        DateTime WriteTime = new DateTime(2024, 6, 1, 8, 30, 0);
        File.SetLastWriteTime(Broken, WriteTime);

        List<EHReplayFileEntry> Entries = EHReplayFileEntry.LoadFolder(Folder);

        Assert.AreEqual(2, Entries.Count);
        // Not named after a time, so it goes by when it was written, which is newer
        Assert.AreEqual("Broken", Entries[0].GetFileName());
        Assert.IsFalse(Entries[0].IsReadable());
        Assert.IsNull(Entries[0].Replay);
        Assert.AreEqual(WriteTime, Entries[0].RecordedTime);
        Assert.IsTrue(Entries[1].IsReadable());
        Assert.AreEqual("gura", Entries[1].Replay.Players[0].CharacterId);
    }

    [TestCase("1.1.0", "1.1.0", true)]
    [TestCase("1.1.0", "1.1.1", true)]
    [TestCase("1.1.3", "1.1.0", true)]
    [TestCase("1.1", "1.1.2", true)]
    [TestCase("1.1.0", "1.2.0", false)]
    [TestCase("1.2.0", "1.1.0", false)]
    [TestCase("1.1.0", "1.10.0", false)]
    [TestCase("1.1.0", "2.0.0", false)]
    [TestCase("1.1.0", "2.1.0", false)]
    [TestCase("", "1.1.0", false)]
    [TestCase("beta", "1.1.0", false)]
    public void IsCompatibleVersion_OnlyPatchMayDiffer(string ReplayVersion, string CurrentVersion, bool IsCompatible)
    {
        Assert.AreEqual(IsCompatible, EHReplayData.IsCompatibleVersion(ReplayVersion, CurrentVersion));
    }

    [Test]
    public void LoadFile_TellsIncompatibleFromUnreadable()
    {
        string Broken = Path.Combine(Folder, "Broken.hreplay");
        File.WriteAllBytes(Broken, new byte[20]);

        Assert.IsFalse(EHReplayFileEntry.LoadFile(SaveReplay("Current.hreplay", Application.version)).IsFromIncompatibleVersion());
        Assert.IsTrue(EHReplayFileEntry.LoadFile(SaveReplay("Old.hreplay", "0.0.1")).IsFromIncompatibleVersion());
        Assert.IsFalse(EHReplayFileEntry.LoadFile(Broken).IsFromIncompatibleVersion());
    }

    [Test]
    public void LoadFolder_IgnoresOtherFiles()
    {
        SaveReplay("20240101_120000_gura.hreplay");
        File.WriteAllText(Path.Combine(Folder, "notes.txt"), "not a replay");

        Assert.AreEqual(1, EHReplayFileEntry.LoadFolder(Folder).Count);
    }

    [Test]
    public void LoadFolder_MissingFolderIsEmpty()
    {
        Assert.AreEqual(0, EHReplayFileEntry.LoadFolder(Path.Combine(Folder, "Missing")).Count);
    }
}
