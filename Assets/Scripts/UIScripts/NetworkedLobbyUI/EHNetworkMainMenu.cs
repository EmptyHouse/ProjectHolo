using System.Collections;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo.UI;
using UnityEngine;

public class EHNetworkMainMenu : EHBaseScene
{
    public SceneField LobbyScene;

    protected override void Awake()
    {
        base.Awake();
        AssociatedHUD.GetComponent<Canvas>().worldCamera = Camera.main;
    }

    public override void OnRebindButtonPressed(bool IsDown, int Index)
    {
        base.OnRebindButtonPressed(IsDown, Index);
        if (IsDown)
        {
            AssociatedHUD.PushScene("CharacterSelect");
        }
    }

    public override void OnBackButtonPressed(bool IsDown, int Index)
    {
        base.OnBackButtonPressed(IsDown, Index);
        if (IsDown)
        {
            EHGameInstance.Instance.LoadLevel(LobbyScene);
        }
    }
}
