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
            OpenCharacterSelectScreen();
        }
    }
    
    public void OnReturnToLobbyButtonPressed()
    {
        ReturnToLobbyScreen();
    }

    public void OnQuickMatchButtonPressed()
    {
        Debug.Log("match making pressed");
    }

    public void OnChangeCharacterButtonPressed()
    {
        OpenCharacterSelectScreen();
    }

    public override void OnBackButtonPressed(bool IsDown, int Index)
    {
        base.OnBackButtonPressed(IsDown, Index);
        if (IsDown)
        {
            ReturnToLobbyScreen();
        }
    }

    private void ReturnToLobbyScreen()
    {
        EHGameInstance.Instance.LoadLevel(LobbyScene);
    }

    private void OpenCharacterSelectScreen()
    {
        AssociatedHUD.PushScene("CharacterSelect");
    }
}
