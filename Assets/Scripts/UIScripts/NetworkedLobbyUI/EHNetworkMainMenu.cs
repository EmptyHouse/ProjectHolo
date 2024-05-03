using System.Collections;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo.UI;
using Unity.Services.Lobbies.Models;
using UnityEngine;


public class EHNetworkMainMenu : EHBaseScene
{
    private enum ENetworkState
    {
        
    }
    
    [SerializeField] private SceneField LobbyScene;
    
    protected override void Awake()
    {
        base.Awake();
        AssociatedHUD.GetComponent<Canvas>().worldCamera = Camera.main;
    }

    protected override void Start()
    {
        base.Start();
        if (Application.platform == RuntimePlatform.WebGLPlayer)
        {
            StartCoroutine(ShowWebGLMessage());
            return;
        }
        BeginLoginAuthentication();
    }

    private IEnumerator ShowWebGLMessage()
    {
        EHNetworkMessage MessageScene = (EHNetworkMessage)AssociatedHUD.FindSceneByName("Notice");
        MessageScene.ShowMessage("Please Download the Game To Access Online Features!");
        yield return new WaitForSecondsRealtime(3.5f);
        OnReturnToLobbyButtonPressed();
    }

    private async void BeginLoginAuthentication()
    {
        if (EHAuthenticationService.IsSignedIn())
        {
            return;
        }

        EHNetworkMessage MessageScene = (EHNetworkMessage)AssociatedHUD.FindSceneByName("Notice");
        MessageScene.ShowMessage("Mul_SnIn");
        await EHAuthenticationService.Login();
        AssociatedHUD.PopScene(MessageScene);
    }

    private void Logout()
    {
        EHAuthenticationService.Logout();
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
        EHGameInstance.Instance.Player1InputDevice = AssociatedHUD.UIPlayerController.LastUsedDevice;
        EHGameInstance.Instance.Player2InputDevice = AssociatedHUD.UIPlayerController.LastUsedDevice;
        CreateOrJoinAMatch();
    }

    private void CreateOrJoinAMatch()
    {
        EHNetworkMessage MessageScene = (EHNetworkMessage)AssociatedHUD.FindSceneByName("Notice");
        MessageScene.ShowMessage("Mul_Src");
        EHNetworkManager.Instance.CreateOrJoinLobby();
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
        Logout();
        EHGameInstance.Instance.LoadLevel(LobbyScene);
    }

    private void OpenCharacterSelectScreen()
    {
        AssociatedHUD.PushScene("CharacterSelect");
    }
}
