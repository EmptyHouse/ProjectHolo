using System.Collections;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo.Network;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

public class EHNetworkedGameMode_DelayBased : EHLocalGameMode
{
    private int MaxTimeToWait = 120;
    private int DelayBetweenSends = 10;
    private int Time = 0;
    private byte PlayerId = byte.MaxValue;
    private EHNetworkedPlayer LocalPlayer;
    private EHNetworkedPlayer NonLocalPlayer;
    private EHPlayerController CachedPlayerController;

    protected override void Awake()
    {
        base.Awake();
    }

    protected override void Start()
    {
        base.Start();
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
    }

    protected override void FixedUpdate()
    {
        DebugDisplay();
        bool IsInMatchState = GameState.CurrentMatchState == EHGameState.EMatchState.InMatch;
        if (IsInMatchState)
        {
            if (NonLocalPlayer.LastSyncedFrame < GameState.CurrentFrame - EHBaseController.InputButtonDelay)
            {
                ++Time;
                if (Time > MaxTimeToWait)
                {
                    // Kill
                }

                if (Time % DelayBetweenSends == 0)
                {
                    AttemptSendPlayerInput();
                }
                return;
            }
        }

        Time = 0;
        base.FixedUpdate();
        if (IsInMatchState)
        {
            AttemptSendPlayerInput();
        }
    }

    protected override void InitializeInputDelay()
    {
        EHBaseController.InputButtonDelay = EHBaseController.OnlineInputButtonDelay;
    }

    private void AttemptSendPlayerInput()
    {
        ushort Frame = (ushort)(GameState.CurrentFrame - 1);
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
}
