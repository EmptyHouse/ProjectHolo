using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace EmptyHouseGames.ProjectHolo.Replay
{
    /// <summary>
    /// A replay file in the replay folder, read for the replay list. Files that can't be read are still listed, so they
    /// can be deleted.
    /// </summary>
    public class EHReplayFileEntry
    {
        // The start of the names GetNewFilePath gives
        private const string FileNameTimeFormat = "yyyyMMdd_HHmmss";

        private readonly string filePath;
        private readonly EHReplayData replay;
        private readonly DateTime recordedTime;

        public string FilePath => filePath;
        /// <summary>Null if the file couldn't be read</summary>
        public EHReplayData Replay => replay;
        public DateTime RecordedTime => recordedTime;

        private EHReplayFileEntry(string FilePath, EHReplayData Replay, DateTime RecordedTime)
        {
            filePath = FilePath;
            replay = Replay;
            recordedTime = RecordedTime;
        }

        public bool IsReadable() => replay != null;

        /// <summary>True if the file is fine, but this version of the game no longer plays it</summary>
        public bool IsFromIncompatibleVersion() => IsReadable() && !replay.IsCompatible();

        public string GetFileName() => Path.GetFileNameWithoutExtension(filePath);

        /// <summary>
        /// Reads every replay in the folder, newest first
        /// </summary>
        public static List<EHReplayFileEntry> LoadFolder(string Folder)
        {
            List<EHReplayFileEntry> Entries = new List<EHReplayFileEntry>();
            if (!Directory.Exists(Folder)) return Entries;
            foreach (string FilePath in Directory.GetFiles(Folder, "*" + EHReplayData.FileExtension))
            {
                Entries.Add(LoadFile(FilePath));
            }
            // Newest first, and by name when two were saved in the same second
            Entries.Sort((A, B) =>
            {
                int ByTime = B.recordedTime.CompareTo(A.recordedTime);
                return ByTime != 0 ? ByTime : string.CompareOrdinal(B.filePath, A.filePath);
            });
            return Entries;
        }

        public static EHReplayFileEntry LoadFile(string FilePath)
        {
            EHReplayData Replay = null;
            try
            {
                Replay = EHReplayData.Load(FilePath);
            }
            catch (Exception Error) when (Error is IOException || Error is InvalidDataException || Error is UnauthorizedAccessException)
            {
                UnityEngine.Debug.LogWarning($"Can't read the replay {Path.GetFileName(FilePath)}: {Error.Message}");
            }
            return new EHReplayFileEntry(FilePath, Replay, GetRecordedTime(FilePath));
        }

        // The name says when it was saved. Files named some other way fall back to when they were last written.
        private static DateTime GetRecordedTime(string FilePath)
        {
            string FileName = Path.GetFileName(FilePath);
            if (FileName.Length >= FileNameTimeFormat.Length && DateTime.TryParseExact(FileName.Substring(0, FileNameTimeFormat.Length),
                    FileNameTimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime NameTime))
            {
                return NameTime;
            }
            return File.GetLastWriteTime(FilePath);
        }
    }
}
