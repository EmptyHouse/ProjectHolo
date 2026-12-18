using UnityEngine;

using EmptyHouseGames.ProjectHolo.Controllers;
using EmptyHouseGames.ProjectHolo.DataTables;
using EmptyHouseGames.ProjectHolo.Managers;

namespace EmptyHouseGames.ProjectHolo.Replay
{
    /// <summary>
    /// Plays a replay: a local match where every player is an EHReplayController. Replays of local and online matches
    /// both play here. They use the same countdown length, so their inputs line up the same way.
    /// </summary>
    public class EHReplayGameMode : EHLocalGameMode
    {
        // Set by PlayReplay, for the game mode of the scene it loads
        private static EHReplayData ReplayToPlay;

        protected override bool UsesEndMatchMenu() => false;

        /// <summary>
        /// Leaves the current scene and plays the replay
        /// </summary>
        /// <returns>False if the replay can't be played, with the reason logged</returns>
        public static bool PlayReplay(EHReplayData Replay)
        {
            EHGameInstance GameInstance = EHGameInstance.Instance;
            EHWorldDataRow Stage = GameInstance.DataTableManager.GetWorldDataById(Replay.WorldId);
            if (Stage == null)
            {
                Debug.LogError($"Can't play the replay: there is no stage called '{Replay.WorldId}'");
                return false;
            }
            if (Replay.GameVersion != Application.version)
            {
                Debug.LogWarning($"This replay is from version {Replay.GameVersion} and may play out differently on {Application.version}");
            }

            EHMatchConfig MatchConfig = new EHMatchConfig()
            {
                GameModeType = EGameModeType.Replay,
                WorldId = Replay.WorldId,
                WinRounds = Replay.RoundsToWin,
                PlayerConfigs = new FPlayerMatchConfig[Replay.Players.Count],
            };
            for (int i = 0; i < Replay.Players.Count; ++i)
            {
                MatchConfig.PlayerConfigs[i] = new FPlayerMatchConfig()
                {
                    CharacterController = GameInstance.ControllerCollection.ReplayController,
                    PlayerId = Replay.Players[i].PlayerId,
                    CharacterId = Replay.Players[i].CharacterId,
                    ColorPalette = Replay.Players[i].ColorPalette,
                };
            }
            ReplayToPlay = Replay;
            GameInstance.SetGameConfig(MatchConfig);
            GameInstance.LoadLevel(GameInstance.DataTableManager.GetGameModeSceneFromId(EGameModeType.Replay).GameSceneToLoad, Stage.SceneToLoad);
            return true;
        }

        protected override void LoadFromMatchConfig(EHMatchConfig gameConfig, FWorldSettings WorldSettings)
        {
            base.LoadFromMatchConfig(gameConfig, WorldSettings);
            for (int i = 0; i < GameState.PlayerControllers.Count; ++i)
            {
                ((EHReplayController)GameState.PlayerControllers[i]).LoadInputs(ReplayToPlay.Players[i]);
            }
        }
    }
}
