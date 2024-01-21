using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class EHNetworkedLobbyScene : EHBaseScene
{
    private const int MaxLobbiesToPull = 25;
    [SerializeField]
    private EHScrollBox<EHNetworkLobbyButton> LobbyScrollbox;
    [SerializeField] 
    private EHNetworkLobbyButton LobbyButtonPrefab;
    private int LobbyIndex;

    protected override void Awake()
    {
        base.Awake();
    }

    protected override void Start()
    {
        base.Start();
        TestOutLobbyButtonSpawning();
    }

    private void TestOutLobbyButtonSpawning()
    {
        HideAllLobbyButtons();
        for (int i = 0; i < MaxLobbiesToPull; ++i)
        {
            EHNetworkLobbyButton LobbyButton = GetLobbyButtonAtIndex(i);
        }
    }

    private void HideAllLobbyButtons()
    {
        LobbyScrollbox.HideAllItems();
    }

    private EHNetworkLobbyButton GetLobbyButtonAtIndex(int Index)
    {
        if (Index < 0)
        {
            Debug.LogWarning("Invalid Index");
            return null;
        }

        EHNetworkLobbyButton LobbyButton = LobbyScrollbox.GetItemAtIndex(Index);
        if (LobbyButton == null)
        {
            EHNetworkLobbyButton NewLobbyButton = LobbyScrollbox.AddItem(LobbyButtonPrefab);
            NewLobbyButton.OnButtonPressedEvent.AddListener(OnLobbyButtonPressed);
            return NewLobbyButton;
        }

        LobbyButton.gameObject.SetActive(true);
        return LobbyButton;
    }

    private void OnLobbyButtonPressed()
    {
        Debug.Log("Button Was Pressed");
    }


    #region events
    public void RefreshLobbies()
    {
        
    }
    #endregion events
}
