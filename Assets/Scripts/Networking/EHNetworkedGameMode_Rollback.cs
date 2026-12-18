using System.Collections;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo.Controllers;
using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.UI.HUD;
using EmptyHouseGames.ProjectHolo.UI.Networked;
using UnityEngine;
using UnityEngine.Events;

namespace EmptyHouseGames.ProjectHolo.Network
{
    public enum ESyncState
    {
        SyncingOpponent,
        Ready,
        EndSync,
    }

    /// <summary>
    /// The online game mode. It uses rollback:
    /// we keep playing on a guess of the other player's inputs, and when the real ones turn out different we rewind to
    /// the first wrong frame and replay. See EHRollbackInputSync for how inputs are numbered and guessed.
    /// </summary>
    public class EHNetworkedGameMode_Rollback : EHLocalGameMode
    {
        public UnityAction<bool> OnRollbackStateChanged;
        private const int MaxTimeToWait = 600;
        // How often to send between rounds. While a round is running we send every frame
        private const int DelayBetweenSends = 5;
        private int Time = 0;
        private byte PlayerId = byte.MaxValue;
        private EHNetworkedPlayer LocalPlayer;
        private EHNetworkedPlayer NonLocalPlayer;
        private ESyncState CurrentSyncState;
        private EHRollbackInputSync InputSync;
        private int SendCounter;
        // InputSync counts frames from the start of the round (GetRoundFrame). Controllers and saved states use
        // r_CurrentFrame, which keeps counting for the whole match.
        // The round frame being simulated. GameState.GetRoundFrame moves on before the frame is completely done
        private int SimulatedFrame;
        private bool IsDisconnecting;

        // Every this many frames, both players compare a fingerprint of the game state
        private const int FingerprintInterval = 60;
        private int NextFingerprintFrame;
        private readonly Dictionary<long, FStateFingerprint> LocalFingerprints = new Dictionary<long, FStateFingerprint>();
        private readonly Dictionary<long, FStateFingerprint> RemoteFingerprints = new Dictionary<long, FStateFingerprint>();

        protected override void Start()
        {
            base.Start();
            // Only the host loads the stage, but both players need to know which one it is to save a replay
            if (EHMatchmakingService.GetLobby() != null)
            {
                EHGameInstance.Instance.GameConfig.WorldId = EHMatchmakingService.GetLobby().Data[EHNetworkContants.StageKey].Value;
            }
            GameState.OnCurrentGameStateChanged += OnMatchStateChanged;
            EHNetworkedPlayer[] Players = FindObjectsOfType<EHNetworkedPlayer>();
            foreach (EHNetworkedPlayer Player in Players)
            {
                if (Player.IsLocalPlayer) LocalPlayer = Player;
                if (!Player.IsLocalPlayer) NonLocalPlayer = Player;
            }

            if (LocalPlayer)
            {
                PlayerId = LocalPlayer.PlayerData.Value.PlayerId;
            }
        
            // InitializeSyncRequestIfHost();

            // if (NonLocalPlayer)
            // {
            //     NonLocalPlayer.SendPingRequestToOpponent();
            // }
        }

        // Everything here is per tick (Time and SendCounter count ticks), so it runs on the fixed step like the local mode
        protected override void FixedUpdate()
        {
            DebugDisplay();
            if (CurrentSyncState != ESyncState.Ready)
            {
                Time++;
                if (Time > MaxTimeToWait * 3)
                {
                    // Kill
                    BeginDisconnect();
                }
                return;
            }
            if (!LocalPlayer || !NonLocalPlayer)
            {
                // Once the match is decided it doesn't matter who leaves first
                if (GameState.r_MatchState >= EHGameState.EMatchState.EndMatch) base.FixedUpdate();
                else BeginDisconnect();
                return;
            }

            // The countdown is played in step like the fight, because inputs made during it can come out when the fight starts
            if (!GameState.IsRoundRunning())
            {
                // Both sides get through intros and round transitions on their own. Keep sending, so the other player
                // gets the last inputs of the round
                if (++SendCounter % DelayBetweenSends == 0) SendInputs();
                Time = 0;
                base.FixedUpdate();
                return;
            }

            CorrectWrongPredictions();
            // The correction may have ended the round
            if (GameState.IsRoundRunning())
            {
                SendFingerprintIfConfirmed();
                UpdateMatchFrame();
            }
        }

        private void UpdateMatchFrame()
        {
            int Frame = GameState.r_CurrentFrame;
            int RoundFrame = GameState.GetRoundFrame();
            if (InputSync.NeedsLocalInput(RoundFrame))
            {
                EHBaseController LocalController = GameState.GetPlayerControllerByIndex(PlayerId - 1);
                LocalController.TickInput();
                InputSync.AddLocalInput((byte)LocalController.GetTrueButtonInputAtFrame(Frame));
            }
            SendInputs();

            if (!InputSync.CanSimulateFrame(RoundFrame))
            {
                if (++Time > MaxTimeToWait) BeginDisconnect();
                return;
            }
            Time = 0;
            if (InputSync.ShouldWaitForTimeSync()) return;

            GameSerializationManager.SaveGameState();
            // A held frame has been simulated before, when it was undone. Don't play its sounds twice
            IsResimulating = InputSync.IsHeldFrame(RoundFrame);
            try
            {
                base.FixedUpdate();
            }
            finally
            {
                IsResimulating = false;
            }
            UndoFrameIfRoundEndWasBlocked(Frame);
        }

        private void CorrectWrongPredictions()
        {
            int FirstWrongFrame = InputSync.TakeRollbackFrame();
            if (FirstWrongFrame < 0 || FirstWrongFrame >= GameState.GetRoundFrame()) return;
            if (!RollbackAndReplay(GameState.r_RoundStartFrame + FirstWrongFrame))
            {
                Debug.LogError($"Rollback failed: no saved state for round frame {FirstWrongFrame} (current round frame " +
                               $"{GameState.GetRoundFrame()}). The players are now out of sync.");
            }
        }

        // A KO only counts once we have both players' inputs for it
        protected override bool CanEndRound() => InputSync.IsFrameConfirmed(SimulatedFrame);

        protected override void OnRoundEndBlocked(int Frame) => InputSync.HoldUntilConfirmed(Frame - GameState.r_RoundStartFrame);

        /// <summary>
        /// Sends the fingerprint of the next checked frame once nothing can change it anymore
        /// </summary>
        private void SendFingerprintIfConfirmed()
        {
            int Frame = NextFingerprintFrame;
            // The save for a frame holds the state before it was simulated, so the frames before it must be confirmed
            if (Frame >= GameState.GetRoundFrame() || !InputSync.IsFrameConfirmed(Frame - 1)) return;
            NextFingerprintFrame += FingerprintInterval;
            if (!GameSerializationManager.TryGetSavedFingerprint(GameState.r_RoundStartFrame + Frame, out ulong Total, out ushort[] ObjectHashes)) return;

            FStateFingerprint Fingerprint = new FStateFingerprint()
            {
                Round = GameState.r_CurrentMatchRound,
                Frame = Frame,
                Total = Total,
                ObjectHashes = ObjectHashes,
            };
            LocalPlayer.SendFingerprint(Fingerprint);
            LocalFingerprints[FingerprintKey(Fingerprint)] = Fingerprint;
            CompareFingerprints(FingerprintKey(Fingerprint));
        }

        public void OnFingerprintReceived(FStateFingerprint Fingerprint)
        {
            RemoteFingerprints[FingerprintKey(Fingerprint)] = Fingerprint;
            CompareFingerprints(FingerprintKey(Fingerprint));
        }

        private static long FingerprintKey(FStateFingerprint Fingerprint) => ((long)Fingerprint.Round << 32) | (uint)Fingerprint.Frame;

        private void CompareFingerprints(long Key)
        {
            if (!LocalFingerprints.TryGetValue(Key, out FStateFingerprint Local) ||
                !RemoteFingerprints.TryGetValue(Key, out FStateFingerprint Remote))
            {
                return;
            }
            LocalFingerprints.Remove(Key);
            RemoteFingerprints.Remove(Key);
            if (Local.Total == Remote.Total) return;

            // Same as a disconnect: the match can't be trusted anymore
            System.Text.StringBuilder Report = new System.Text.StringBuilder();
            Report.AppendLine($"[Rollback] Desync: the players' game states differ at round {Local.Round}, frame {Local.Frame}. " +
                              "Ending the match. Objects that differ:");
            if (Local.ObjectHashes.Length != Remote.ObjectHashes.Length)
            {
                Report.AppendLine($" - the number of saved objects: {Local.ObjectHashes.Length} here, {Remote.ObjectHashes.Length} " +
                                  "for the other player. Objects were created in a different order");
            }
            int Count = Mathf.Min(Local.ObjectHashes.Length, Remote.ObjectHashes.Length);
            int Listed = 0;
            for (int i = 0; i < Count && Listed < 20; ++i)
            {
                if (Local.ObjectHashes[i] == Remote.ObjectHashes[i]) continue;
                Report.AppendLine(" - " + GameSerializationManager.DescribeSerializable(i));
                ++Listed;
            }
            Debug.LogError(Report.ToString());
            BeginDisconnect();
        }

        public void OnInputPacketReceived(FInputPacket Packet)
        {
            InputSync?.ReceivePacket(Packet, GameState.IsRoundRunning() ? GameState.GetRoundFrame() : 0);
        }

        private void SendInputs()
        {
            LocalPlayer.SendInputs(InputSync.BuildPacket());
        }

        /// <summary>
        /// Gives both controllers their inputs for the frame about to be simulated, for new and replayed frames alike
        /// </summary>
        private void AssignInputsForFrame()
        {
            SimulatedFrame = GameState.GetRoundFrame();
            int Frame = GameState.r_CurrentFrame;
            int LocalIndex = PlayerId - 1;
            GameState.GetPlayerControllerByIndex(LocalIndex).AssignButtonInputAtFrame(Frame,
                (EHBaseController.EButtonInput)InputSync.GetLocalInputForFrame(SimulatedFrame));
            GameState.GetPlayerControllerByIndex(1 - LocalIndex).AssignButtonInputAtFrame(Frame,
                (EHBaseController.EButtonInput)InputSync.GetRemoteInputForFrame(SimulatedFrame));
        }

        protected override void UpdateControllerInputs()
        {
            AssignInputsForFrame();
        }

        protected override void UpdateReplayedControllerInputs()
        {
            AssignInputsForFrame();
        }

        public override bool IsOnlineMatch() => true;

        public override void PauseGame(int PlayerNum)
        {
            // Don't allow pausing during networked games. It would stop only the local player and desync the match
        }

        protected override void InitializeInputDelay()
        {
            EHBaseController.InputButtonDelay = EHBaseController.OnlineInputButtonDelay;
            InputSync = new EHRollbackInputSync(EHBaseController.InputButtonDelay);
        }

        private void DebugDisplay()
        {
            EHDebugUI.Instance.PrintMessage($"CurrentFrame {GameState.r_CurrentFrame} \n" +
                                            $"Frames guessed {InputSync.LastLocalInput - InputSync.LastRemoteInput - EHBaseController.InputButtonDelay}\n" +
                                            $"Inputs unconfirmed {InputSync.LastLocalInput - InputSync.LastAckedInput}");
        }

        private void OnMatchStateChanged(EHGameState.EMatchState MatchState, EHGameState.EMatchState OldState)
        {
            if (OldState == EHGameState.EMatchState.InMatch && MatchState != EHGameState.EMatchState.InMatch)
            {
                InputSync.EndRound(SimulatedFrame);
                NextFingerprintFrame = 0;
            }

            if (MatchState == EHGameState.EMatchState.EndMatch)
            {
                EHGameUserSettings Settings = EHGameInstance.Instance.GetGameUserSettings();
                if (Settings)
                {
                    bool WasLocalPlayerWinner = GameState.GetWinner() == PlayerId - 1;
                    Settings.IncrementOnlineGamesPlayed(WasLocalPlayerWinner);
                }
            }
        }

        private float OpponentPingAverage;
        private int PingCount;
        private const int MaxPingCount = 3;

        public void OnOpponentPingReceived(float Delay, bool GameModeReady)
        {
            if (!GameModeReady)
            {
                NonLocalPlayer?.SendPingRequestToOpponent();
                return;
            }
            PingCount++;
            OpponentPingAverage += Delay;
            if (PingCount < MaxPingCount)
            {
                NonLocalPlayer?.SendPingRequestToOpponent();
                return;
            }

            float FinalPingAverage = OpponentPingAverage / PingCount;
            StartCoroutine(DelayStartGame(FinalPingAverage * 0.5f));
            NonLocalPlayer?.StartMatchRPC();
        }

        private IEnumerator DelayStartGame(float Delay)
        {
            yield return new WaitForSecondsRealtime(Delay);
            SetNetworkedSyncState(ESyncState.Ready);
        }

        public void SetNetworkedSyncState(ESyncState SyncState)
        {
            CurrentSyncState = SyncState;
        }

        public override void ReturnToLobbyAfterMatchEnd()
        {
            // Leaving the lobby waits on web requests before it shuts the connection down. Loading the menu first would
            // destroy the networked players while still connected, which only the host may do
            EHNetworkManager.Instance?.Shutdown();
            EHMatchmakingService.LeaveLobby();
            EHGameInstance.Instance.LoadLevel(CharacterSelectReturnToScene);
            gameObject.SetActive(false); // Don't allow to update after beginning transitions
        }

        private void BeginDisconnect()
        {
            if (IsDisconnecting) return;
            IsDisconnecting = true;
            StartCoroutine(PlayerDisconnectedCoroutine());
        }

        private IEnumerator PlayerDisconnectedCoroutine()
        {
            EHBaseScene Scene = EHGameInstance.Instance.GameHUD.FindSceneByName("Notice");
            if (Scene != null)
            {
                EHNetworkMessage MessagePopup = (EHNetworkMessage) Scene;
                MessagePopup.ShowMessage("Mul_Dis");
            }

            yield return new WaitForSecondsRealtime(5);
            ReturnToLobbyAfterMatchEnd();
        }

        // Keep the screen covered until the match actually starts ticking. The host loads the stage additively once both
        // players have loaded this scene (EHNetworkManager), then the players sync, and nothing moves until both are
        // Ready (the host after half the measured ping, the other player on StartMatchRPC), so both reveal together.
        // Read-only: only the screen fade uses this.
        public override bool IsWaitingToRevealScene =>
            UnityEngine.SceneManagement.SceneManager.sceneCount < 2 || CurrentSyncState == ESyncState.SyncingOpponent;

        public bool IsBackgroundWorldReady { get; private set; }
        public override void OnBackgroundWorldReady()
        {
            base.OnBackgroundWorldReady();
            IsBackgroundWorldReady = true;
        
        }

        public void BeginPlayerSync()
        {
            if (NonLocalPlayer != null)
            {
                NonLocalPlayer.SendPingRequestToOpponent();
            }
        }
    
        // This mode saves and rolls back on its own, so the local rollback test must not run here
        protected override bool AllowsRollbackTest => false;

        // private void InitializeSyncRequestIfHost()
        // {
        //     if (LocalPlayer != null && LocalPlayer.IsHost)
        //     {
        //         NonLocalPlayer?.SendPingRequestToOpponent();
        //     }
        // }
    }
}