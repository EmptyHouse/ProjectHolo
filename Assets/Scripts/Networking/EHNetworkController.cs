using Photon.Bolt;
using UnityEngine;
using EmptyHouseGames.ProjectHolo.Core;

public class EHNetworkController : GlobalEventListener
{
    public static EHNetworkController Instance
    {
        get
        {
            return instance;
        }
    }

    private static EHNetworkController instance;
    private byte playerId;

    private void Awake()
    {
        instance = this;
        playerId = (byte)(BoltNetwork.IsServer ? 0 : 1);
    }
    #region override methods
    public override void OnEvent(PlayerInputEvent evnt)
    {
        Debug.LogWarning("PlayerInput: " + evnt.Input + "  PlayerId: " + evnt.PlayerId);
        if (evnt.PlayerId != this.playerId)
        {
            EHGameInstance.Instance.GameState.PlayerControllers[evnt.PlayerId].SetCurrentInputState((EHBaseController.EButtonInput)evnt.Input);
        }
        
    }

    public void SendPlayerInput(byte PlayerId, ushort ButtonInput)
    {
        PlayerInputEvent playerInput = PlayerInputEvent.Create(GlobalTargets.Everyone);
        playerInput.Input = ButtonInput;
        playerInput.PlayerId = this.playerId ;
        playerInput.Send();
    }
    #endregion override methods
}

public struct FNetworkedControlState
{
    public byte PlayerId;
    public ushort Frame;
    public ushort InputState;
}
