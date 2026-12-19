using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

using EmptyHouseGames.ProjectHolo.Controllers;
using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.Network;

namespace EmptyHouseGames.ProjectHolo.Replay
{
    public class EHReplayPlayer
    {
        public byte PlayerId;
        public string CharacterId = "";
        public byte ColorPalette;
        // One input per frame of the match, by EHGameState.r_CurrentFrame
        public EHBaseController.EButtonInput[] Inputs = Array.Empty<EHBaseController.EButtonInput>();
    }

    /// <summary>
    /// Everything needed to play a match again: how it was set up, and each player's inputs for the whole match. The
    /// game is deterministic, so the same setup and inputs play out the same way.
    ///
    /// File layout (little endian, "count" is a 7-bit encoded int):
    ///   uint32  Magic "HRPL"
    ///   uint16  FormatVersion
    ///   string  GameVersion
    ///   string  WorldId (the stage's row in the world table)
    ///   byte    RoundsToWin
    ///   count   FrameCount
    ///   byte    Number of players, then for each player:
    ///             byte PlayerId, string CharacterId, byte ColorPalette
    ///             inputs as runs of (byte Input, count Frames) that add up to FrameCount
    ///   uint64  EHStateHash of everything before it, to detect damaged files
    /// </summary>
    public class EHReplayData
    {
        // The first 4 bytes of every replay file, the letters "HRPL". Shows that a file is a replay before reading the rest
        private const uint Magic = 0x4C505248;
        // Raise this when the layout changes
        public const ushort FormatVersion = 1;

        public const string FileExtension = ".hreplay";

        /// <summary>
        /// The folder that saved replays go in. It doesn't exist until the first one is saved
        /// </summary>
        public static string GetReplayFolder() => Path.Combine(Application.persistentDataPath, "Replays");

        /// <summary>
        /// A path in the replay folder named after the current time and the characters
        /// </summary>
        public string GetNewFilePath()
        {
            string SaveTime = DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
            string Characters = string.Join("_vs_", Players.ConvertAll(Player => Player.CharacterId));
            return Path.Combine(GetReplayFolder(), $"{SaveTime}_{Characters}{FileExtension}");
        }

        // The version the replay was recorded on, see IsCompatibleVersion
        public string GameVersion = "";
        public string WorldId = "";
        public byte RoundsToWin;
        public int FrameCount;
        public readonly List<EHReplayPlayer> Players = new List<EHReplayPlayer>();

        /// <summary>
        /// Builds the replay of a match from its setup and the input history of its controllers. Call it when the match
        /// is over: online, that is when every input is confirmed.
        /// </summary>
        /// <returns>Null if the match was too long for the controllers to still have all of its inputs</returns>
        public static EHReplayData CreateFromMatch(EHMatchConfig MatchConfig, EHGameState GameState)
        {
            if (GameState.r_CurrentFrame > EHBaseController.InputHistorySize)
            {
                Debug.LogWarning($"No replay for this match: it lasted {GameState.r_CurrentFrame} frames and controllers only keep {EHBaseController.InputHistorySize}");
                return null;
            }

            EHReplayData Replay = new EHReplayData()
            {
                GameVersion = Application.version,
                WorldId = MatchConfig.WorldId,
                RoundsToWin = (byte)GameState.TotalRoundsToWin,
                FrameCount = GameState.r_CurrentFrame,
            };
            foreach (FPlayerMatchConfig PlayerConfig in MatchConfig.PlayerConfigs)
            {
                // The game mode creates controllers in this order, and none for players without one
                if (PlayerConfig.CharacterController == null) continue;
                EHBaseController Controller = GameState.GetPlayerControllerByIndex(Replay.Players.Count);
                EHReplayPlayer Player = new EHReplayPlayer()
                {
                    PlayerId = PlayerConfig.PlayerId,
                    CharacterId = PlayerConfig.CharacterId,
                    ColorPalette = PlayerConfig.ColorPalette,
                    Inputs = new EHBaseController.EButtonInput[Replay.FrameCount],
                };
                for (int Frame = 0; Frame < Replay.FrameCount; ++Frame)
                {
                    Player.Inputs[Frame] = Controller.GetButtonInputAtFrame(Frame);
                }
                Replay.Players.Add(Player);
            }
            return Replay;
        }

        /// <summary>
        /// True if this version of the game plays the replay out the same way as when it was recorded
        /// </summary>
        public bool IsCompatible() => IsCompatibleVersion(GameVersion, Application.version);

        /// <summary>
        /// Only the last number of major.minor.patch may differ: a patch never changes gameplay, so 1.1.0 and 1.1.1 play
        /// each other's replays, but 1.2.0 and 2.0.0 don't play theirs.
        /// </summary>
        public static bool IsCompatibleVersion(string ReplayVersion, string CurrentVersion)
        {
            if (ReplayVersion == CurrentVersion) return true;
            return Version.TryParse(ReplayVersion, out Version Recorded) && Version.TryParse(CurrentVersion, out Version Current)
                && Recorded.Major == Current.Major && Recorded.Minor == Current.Minor;
        }

        #region file
        public void Save(string FilePath)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(FilePath)));
            File.WriteAllBytes(FilePath, ToBytes());
        }

        /// <exception cref="InvalidDataException">The file is not a replay, is damaged, or has another format version</exception>
        public static EHReplayData Load(string FilePath) => FromBytes(File.ReadAllBytes(FilePath));

        public byte[] ToBytes()
        {
            using MemoryStream Stream = new MemoryStream();
            using BinaryWriter Writer = new BinaryWriter(Stream, Encoding.UTF8);
            Writer.Write(Magic);
            Writer.Write(FormatVersion);
            Writer.Write(GameVersion ?? "");
            Writer.Write(WorldId ?? "");
            Writer.Write(RoundsToWin);
            WriteCount(Writer, FrameCount);
            Writer.Write((byte)Players.Count);
            foreach (EHReplayPlayer Player in Players)
            {
                Writer.Write(Player.PlayerId);
                Writer.Write(Player.CharacterId ?? "");
                Writer.Write(Player.ColorPalette);
                WriteInputs(Writer, Player.Inputs);
            }
            Writer.Flush();
            Writer.Write(EHStateHash.Compute(Stream.GetBuffer(), (int)Stream.Length));
            Writer.Flush();
            return Stream.ToArray();
        }

        /// <exception cref="InvalidDataException">The data is not a replay, is damaged, or has another format version</exception>
        public static EHReplayData FromBytes(byte[] Bytes)
        {
            int BodyLength = Bytes.Length - sizeof(ulong);
            if (BodyLength < sizeof(uint) + sizeof(ushort) || BitConverter.ToUInt32(Bytes, 0) != Magic)
            {
                throw new InvalidDataException("This is not a replay file");
            }
            if (BitConverter.ToUInt64(Bytes, BodyLength) != EHStateHash.Compute(Bytes, BodyLength))
            {
                throw new InvalidDataException("The replay file is damaged");
            }

            using BinaryReader Reader = new BinaryReader(new MemoryStream(Bytes, 0, BodyLength), Encoding.UTF8);
            Reader.ReadUInt32(); // Magic, checked above
            ushort Version = Reader.ReadUInt16();
            if (Version != FormatVersion)
            {
                throw new InvalidDataException($"The replay file has format version {Version}, but this game reads version {FormatVersion}");
            }
            EHReplayData Replay = new EHReplayData()
            {
                GameVersion = Reader.ReadString(),
                WorldId = Reader.ReadString(),
                RoundsToWin = Reader.ReadByte(),
                FrameCount = ReadCount(Reader),
            };
            if (Replay.FrameCount > EHBaseController.InputHistorySize)
            {
                throw new InvalidDataException($"The replay has {Replay.FrameCount} frames, more than a controller can hold");
            }
            int PlayerCount = Reader.ReadByte();
            for (int i = 0; i < PlayerCount; ++i)
            {
                Replay.Players.Add(new EHReplayPlayer()
                {
                    PlayerId = Reader.ReadByte(),
                    CharacterId = Reader.ReadString(),
                    ColorPalette = Reader.ReadByte(),
                    Inputs = ReadInputs(Reader, Replay.FrameCount),
                });
            }
            return Replay;
        }

        // Players hold the same buttons for many frames in a row, so storing runs makes the file much smaller
        private static void WriteInputs(BinaryWriter Writer, EHBaseController.EButtonInput[] Inputs)
        {
            int Frame = 0;
            while (Frame < Inputs.Length)
            {
                int RunStart = Frame;
                while (Frame < Inputs.Length && Inputs[Frame] == Inputs[RunStart]) ++Frame;
                Writer.Write((byte)Inputs[RunStart]);
                WriteCount(Writer, Frame - RunStart);
            }
        }

        private static EHBaseController.EButtonInput[] ReadInputs(BinaryReader Reader, int FrameCount)
        {
            EHBaseController.EButtonInput[] Inputs = new EHBaseController.EButtonInput[FrameCount];
            int Frame = 0;
            while (Frame < FrameCount)
            {
                EHBaseController.EButtonInput Input = (EHBaseController.EButtonInput)Reader.ReadByte();
                int RunLength = ReadCount(Reader);
                if (RunLength == 0 || RunLength > FrameCount - Frame)
                {
                    throw new InvalidDataException("The replay's inputs do not match its number of frames");
                }
                Array.Fill(Inputs, Input, Frame, RunLength);
                Frame += RunLength;
            }
            return Inputs;
        }

        // 7 bits per byte, so small numbers take one byte
        private static void WriteCount(BinaryWriter Writer, int Count)
        {
            uint Remaining = (uint)Count;
            while (Remaining >= 0x80)
            {
                Writer.Write((byte)(Remaining | 0x80));
                Remaining >>= 7;
            }
            Writer.Write((byte)Remaining);
        }

        private static int ReadCount(BinaryReader Reader)
        {
            uint Count = 0;
            for (int Shift = 0; Shift < 35; Shift += 7)
            {
                byte Next = Reader.ReadByte();
                Count |= (uint)(Next & 0x7F) << Shift;
                if ((Next & 0x80) == 0 && Count <= int.MaxValue) return (int)Count;
            }
            throw new InvalidDataException("The replay file has an invalid number");
        }
        #endregion file
    }
}
