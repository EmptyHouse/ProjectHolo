using System.Collections;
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

    public class EHNetworkedGameMode_DelayBased : EHLocalGameMode
    {
        public UnityAction<bool> OnRollbackStateChanged;
        private const int MaxTimeToWait = 600;
        private const int DelayBetweenSends = 5;
        private int Time = 0;
        private byte PlayerId = byte.MaxValue;
        private EHNetworkedPlayer LocalPlayer;
        private EHNetworkedPlayer NonLocalPlayer;
        private ESyncState CurrentSyncState;
        public int RoundFrameOffset { get; private set; } = 0;

        protected override void Start()
        {
            base.Start();
            GameState.OnCurrentGameStateChanged += OnMatchStateChanged;
            GameState.OnResetRound += OnResetRound;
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

        protected override void Update()
        {
            DebugDisplay();
            if (CurrentSyncState != ESyncState.Ready)
            {
                Time++;
                if (Time > MaxTimeToWait * 3)
                {
                    // Kill
                    StartCoroutine(PlayerDisconnectedCoroutine());
                }
                return;
            }
            int Frame = GameState.r_CurrentFrame + RoundFrameOffset;
            bool IsInMatchState = GameState.r_MatchState == EHGameState.EMatchState.InMatch;
            if (IsInMatchState)
            {
                UpdateControllerInputs_Internal();
                AttemptSendPlayerInput((ushort)Frame);

                if (LocalPlayer.LastSyncedFrame < Frame)
                {
                    // EHBaseController Controller = GameState.GetPlayerControllerByIndex(PlayerId - 1);
                    // EHBaseController.EButtonInput RandomInput =
                    //     (EHBaseController.EButtonInput) UnityEngine.Random.Range(0, 256);
                    // Controller.AssignTrueButtonInputAtFrame(Frame, RandomInput);
                }
            
                if (NonLocalPlayer.LastSyncedFrame < Frame-EHBaseController.InputButtonDelay || 
                    LocalPlayer.LastSyncedFrame - LocalPlayer.LastAckedFrame >= 10) // TODO - replace this with something else entirely...
                {
                    ++Time;
                    if (Time > MaxTimeToWait)
                    {
                        // Kill
                        StartCoroutine(PlayerDisconnectedCoroutine());
                    }
            
                    if (Time % DelayBetweenSends == 0)
                    {
                        AttemptSendPlayerInput((ushort)Frame);
                    
                    }
                    return;
                }
            }
            else if (LocalPlayer.LastAckedFrame < RoundFrameOffset - 1 && NonLocalPlayer.LastSyncedFrame < RoundFrameOffset - 1)
            {
                AttemptSendPlayerInput((ushort)(RoundFrameOffset - 1));
                return;
            }
            Time = 0;
            if (IsInMatchState)
            {
                GameSerializationManager.SaveGameState();
            }
            base.Update();
        }

        protected override void UpdateControllerInputs()
        {
            // Intentionally left empty so we can update controller inputs manually for networking games
        }

        public override void PauseGame(int PlayerNum)
        {
            // Don't allow pausing during networked games. It would stop only the local player and desync the match
        }

        protected override void InitializeInputDelay()
        {
            EHBaseController.InputButtonDelay = EHBaseController.OnlineInputButtonDelay;
        }

        private void AttemptSendPlayerInput(ushort Frame)
        {
            int PlayerIndex = PlayerId - 1;
            EHBaseController Controller = GameState.GetPlayerControllerByIndex(PlayerIndex);
            byte Input = (byte) Controller.GetTrueButtonInputAtFrame(Frame - RoundFrameOffset);
            LocalPlayer.AttemptSendInputs(Frame, Input);
        }

        private void DebugDisplay()
        {
            EHDebugUI.Instance.PrintMessage($"CurrentFrame {GameState.r_CurrentFrame} \n" +
                                            $"Last Synced Frame {LocalPlayer.LastSyncedFrame}\n" +
                                            $"Last Acked Frame {LocalPlayer.LastAckedFrame}");
        }

        private void OnMatchStateChanged(EHGameState.EMatchState MatchState, EHGameState.EMatchState OldState)
        {
            if (OldState == EHGameState.EMatchState.InMatch && MatchState != EHGameState.EMatchState.InMatch)
            {
                RoundFrameOffset = LocalPlayer.LastSyncedFrame + 1;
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

        private void OnResetRound()
        {
            // if (LocalPlayer)
            // {
            //     LocalPlayer.ResetInputData();
            // }
            //
            // if (NonLocalPlayer)
            // {
            //     NonLocalPlayer.ResetInputData();
            // }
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
            if (PingCount < MaxPingCount)
            {
                NonLocalPlayer?.SendPingRequestToOpponent();
                OpponentPingAverage += Delay;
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
            EHMatchmakingService.LeaveLobby();
            EHGameInstance.Instance.LoadLevel(CharacterSelectReturnToScene);
            gameObject.SetActive(false); // Don't allow to update after beginning transitions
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
    
        // Game Serialization

        /// <summary>
        /// Called when the remote player's real input differs from what we predicted.
        /// </summary>
        /// <param name="ConflictInputFrame">The round frame the mispredicted input was pressed on. This is the
        /// "true" input frame used by EHBaseController.Get/AssignTrueButtonInputAtFrame, so the input is first read
        /// by the simulation InputButtonDelay frames later.</param>
        public void RollbackToFrame(int ConflictInputFrame)
        {
            // The first simulated frame that read the wrong input. Saves are labeled with the frame they were taken
            // before, so loading this save replays exactly the frames that used the bad prediction.
            int FirstWrongFrame = ConflictInputFrame + EHBaseController.InputButtonDelay;
            if (GameState.r_CurrentFrame <= FirstWrongFrame)
            {
                // We have not simulated that frame yet, so the corrected input will simply be used when we get there
                return;
            }

            if (!RollbackAndReplay(FirstWrongFrame))
            {
                Debug.LogError($"Rollback failed: no saved state for frame {FirstWrongFrame} (current frame " +
                               $"{GameState.r_CurrentFrame}). It is older than {EHGameSerializationManager.MaxRollbackFrames} " +
                               "frames or was never saved. The players are now out of sync.");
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