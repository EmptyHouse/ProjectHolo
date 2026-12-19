using UnityEngine;

using EmptyHouseGames.ProjectHolo.Controllers;
using EmptyHouseGames.ProjectHolo.DataTables;
using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.UI.HUD;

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

        /// <summary>
        /// Playback speeds, slowest first. Each is how many ticks run in the time one tick normally takes.
        /// </summary>
        private static readonly FPlaybackSpeed[] PlaybackSpeeds =
        {
            new FPlaybackSpeed(1, 4),
            new FPlaybackSpeed(1, 2),
            new FPlaybackSpeed(1, 1),
            new FPlaybackSpeed(2, 1),
            new FPlaybackSpeed(3, 1),
        };
        private const int NormalSpeedIndex = 2;

        private int PlaybackSpeedIndex = NormalSpeedIndex;
        private bool IsPlaybackPausedValue;

        protected override bool UsesEndMatchMenu() => false;

        #region monobehaviour methods
        // Speed and pause never change what a tick does, only how often ticks run, so the replay plays out the same.
        // Pausing sets the time scale to 0 instead of changing the match state: a match state change resets the game
        // mode's frame counter, which would shift the timing of intros and round transitions. The check here covers
        // fixed steps already due in the frame that paused.
        protected override void FixedUpdate()
        {
            if (IsPlaybackPausedValue) return;
            base.FixedUpdate();
        }

        private void OnDestroy()
        {
            // Destroy is deferred, so on a scene load the next scene's game mode may already have set its own speed.
            // EHGameInstance also resets this on the next scene load; this covers the time until then.
            if (EHGameInstance.Instance && EHGameInstance.Instance.GameMode == this)
            {
                Time.timeScale = 1;
            }
        }
        #endregion monobehaviour methods

        public override void InitializeGameMode(FWorldSettings WorldSettings)
        {
            base.InitializeGameMode(WorldSettings);
            GameState.OnCurrentGameStateChanged += OnReplayMatchStateChanged;
        }

        #region playback controls
        /// <summary>
        /// False once the replay is over and the screen is fading out
        /// </summary>
        public bool CanControlPlayback()
        {
            return isActiveAndEnabled && GameState.r_MatchState != EHGameState.EMatchState.EndMatchTransition;
        }

        public bool IsPlaybackPaused() => IsPlaybackPausedValue;

        public FPlaybackSpeed GetPlaybackSpeed() => PlaybackSpeeds[PlaybackSpeedIndex];

        public bool IsNormalSpeed() => PlaybackSpeedIndex == NormalSpeedIndex;

        public bool IsSlowestSpeed() => PlaybackSpeedIndex == 0;

        public bool IsFastestSpeed() => PlaybackSpeedIndex == PlaybackSpeeds.Length - 1;

        /// <summary>
        /// Moves one step slower (negative) or faster (positive). Stops at the slowest and fastest speeds.
        /// </summary>
        public void ChangePlaybackSpeed(int Steps)
        {
            if (!CanControlPlayback()) return;
            SetPlaybackSpeedIndex(Mathf.Clamp(PlaybackSpeedIndex + Steps, 0, PlaybackSpeeds.Length - 1));
        }

        public void SetPlaybackPaused(bool IsPaused)
        {
            if (IsPaused && !CanControlPlayback()) return;
            IsPlaybackPausedValue = IsPaused;
            ApplyTimeScale();
        }

        /// <summary>
        /// While paused, plays exactly one tick
        /// </summary>
        public void StepOneFrame()
        {
            if (!IsPlaybackPausedValue || !CanControlPlayback()) return;
            // The overlay's animations play on their own, and time is stopped. Before the tick, which may start the next one
            if (EHGameInstance.Instance.GameHUD is EHGameHUD GameHUD) GameHUD.StepOverlayOneFrame();
            TickGameFrame();
        }

        private void SetPlaybackSpeedIndex(int SpeedIndex)
        {
            PlaybackSpeedIndex = SpeedIndex;
            ApplyTimeScale();
        }

        // The game ticks once per fixed step (see EHLocalGameMode.FixedUpdate), and fixed steps follow the time scale, so
        // this sets the tick rate. Unlike changing Time.fixedDeltaTime, it also keeps everything that plays on its own,
        // such as the round transitions and the stage, in step with the ticks. The simulation itself never reads it.
        private void ApplyTimeScale()
        {
            FPlaybackSpeed Speed = GetPlaybackSpeed();
            Time.timeScale = IsPlaybackPausedValue ? 0 : (float)Speed.Numerator / Speed.Denominator;
        }

        private void OnReplayMatchStateChanged(EHGameState.EMatchState MatchState, EHGameState.EMatchState OldState)
        {
            // The replay is over: let it fade out and leave at the normal speed
            if (MatchState != EHGameState.EMatchState.EndMatchTransition) return;
            IsPlaybackPausedValue = false;
            SetPlaybackSpeedIndex(NormalSpeedIndex);
        }
        #endregion playback controls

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
            if (!Replay.IsCompatible())
            {
                Debug.LogError($"Can't play the replay: it is from version {Replay.GameVersion} and would play out differently on {Application.version}");
                return false;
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

        /// <summary>
        /// Plays the replay that is playing now again from the start
        /// </summary>
        public static void RestartReplay()
        {
            EHGameInstance GameInstance = EHGameInstance.Instance;
            if (GameInstance.GameMode) GameInstance.GameMode.gameObject.SetActive(false); // Don't update after beginning transitions
            PlayReplay(ReplayToPlay);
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

    /// <summary>
    /// A replay speed as a fraction of normal speed, such as 1/2 or 3/1
    /// </summary>
    public readonly struct FPlaybackSpeed
    {
        public readonly int Numerator;
        public readonly int Denominator;

        public FPlaybackSpeed(int Numerator, int Denominator)
        {
            this.Numerator = Numerator;
            this.Denominator = Denominator;
        }

        /// <summary>
        /// "1/2x", "3x"
        /// </summary>
        public override string ToString() => Denominator == 1 ? $"{Numerator}x" : $"{Numerator}/{Denominator}x";
    }
}
