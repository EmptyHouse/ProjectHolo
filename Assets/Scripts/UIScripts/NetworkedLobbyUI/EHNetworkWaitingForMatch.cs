using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHNetworkWaitingForMatch : EHBaseScene
{
    public override void OnBackButtonPressed(bool IsDown, int Index)
    {
        base.OnBackButtonPressed(IsDown, Index);
        EHMatchmakingService.LeaveLobby();
        PopMe();
    }
}
