using System;
using System.Collections;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo.Network;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public enum ESyncState
{
    SyncingOpponent,
    Ready,
}

public class EHNetworkedGameMode_DelayBased : EHLocalGameMode
{
    private const int MaxTimeToWait = 600;
    private const int DelayBetweenSends = 5;
    private int Time = 0;
    private byte PlayerId = byte.MaxValue;
    private EHNetworkedPlayer LocalPlayer;
    private EHNetworkedPlayer NonLocalPlayer;
    private EHPlayerController CachedPlayerController;
    private ESyncState CurrentSyncState;
    public int RoundFrameOffset { get; private set; }

    protected override void Start()
    {
        base.Start();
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

        if (NonLocalPlayer)
        {
            NonLocalPlayer.SendPingRequestToOpponent();
        }
    }

    protected override void FixedUpdate()
    {
        if (CurrentSyncState == ESyncState.SyncingOpponent)
        {
            return;
        }
        int Frame = GameState.CurrentFrame + RoundFrameOffset;
        DebugDisplay();
        bool IsInMatchState = GameState.CurrentMatchState == EHGameState.EMatchState.InMatch;
        if (IsInMatchState)
        {
            if (LocalPlayer.LastSyncedFrame < Frame)
            {
                // UpdateControllerInputs_Internal();
                EHBaseController Controller = GameState.GetPlayerControllerByIndex(PlayerId - 1);
                Controller.AssignTrueButtonInputAtFrame(Frame, (EHBaseController.EButtonInput)UnityEngine.Random.Range(0, 256));
                AttemptSendPlayerInput((ushort)Frame);
            }
            
            if (NonLocalPlayer.LastSyncedFrame < Frame-EHBaseController.InputButtonDelay || 
                LocalPlayer.LastSyncedFrame - LocalPlayer.LastAckedFrame >= EHNetworkedPlayer.MaxAckDelay)
            {
                ++Time;
                if (Time > MaxTimeToWait)
                {
                    // Kill
                }

                if (Time % DelayBetweenSends == 0)
                {
                    AttemptSendPlayerInput((ushort)Frame);
                    
                }
                return;
            }
        }
        else if (LocalPlayer.LastAckedFrame < (RoundFrameOffset - 1))
        {
            AttemptSendPlayerInput((ushort)(RoundFrameOffset - 1));
            return;
        }
        Time = 0;
        base.FixedUpdate();
    }

    protected override void UpdateControllerInputs()
    {
        // Intentionally left empty so we can update controller inputs manually for networking games
    }

    protected override void InitializeInputDelay()
    {
        EHBaseController.InputButtonDelay = EHBaseController.OnlineInputButtonDelay;
    }

    private void AttemptSendPlayerInput(ushort Frame)
    {
        int PlayerIndex = PlayerId - 1;
        EHBaseController Controller = GameState.GetPlayerControllerByIndex(PlayerIndex);
        byte Input = (byte) Controller.GetTrueButtonInputAtFrame(Frame);
        LocalPlayer?.AttemptSendInputs(Frame, Input);
    }

    private void DebugDisplay()
    {
        EHDebugUI.Instance.PrintMessage($"CurrentFrame {GameState.CurrentFrame} \n" +
                                        $"Last Synced Frame {LocalPlayer.LastSyncedFrame}\n" +
                                        $"Last Acked Frame {LocalPlayer.LastAckedFrame}");
    }

    private void OnMatchStateChanged(EHGameState.EMatchState MatchState, EHGameState.EMatchState OldState)
    {
        if (OldState == EHGameState.EMatchState.InMatch && MatchState != EHGameState.EMatchState.InMatch)
        {
            RoundFrameOffset += (GameState.CurrentFrame);
        }
    }

    private float OpponentPingAverage;
    private int PingCount;
    private const int MaxPingCount = 3;

    public void OnOpponentPingReceived(float Delay)
    {
        PingCount++;
        if (PingCount < MaxPingCount)
        {
            NonLocalPlayer.SendPingRequestToOpponent();
            OpponentPingAverage += Delay;
        }

        float FinalPingAverage = OpponentPingAverage / PingCount;
        StartCoroutine(DelayStartGame(FinalPingAverage / 2f));
        NonLocalPlayer.StartMatchRPC();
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
}
