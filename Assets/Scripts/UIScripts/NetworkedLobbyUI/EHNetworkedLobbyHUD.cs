using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class EHNetworkedLobbyHUD : EHBaseHUD
{
    [SerializeField] private TMP_Text GameStatText;
    
    protected override void Awake()
    {
        base.Awake();
        UpdateGameStats();;
    }

    private void UpdateGameStats()
    {
        EHGameUserSettings UserSettings = EHGameInstance.Instance.GetGameUserSettings();
        if (UserSettings)
        {
            FOnlineData OnlineData = UserSettings.GetOnlineData();
            GameStatText.text = $"Games Won: {OnlineData.GamesPlayed - OnlineData.GamesWon}\nGames Played: {OnlineData.GamesPlayed}";

        }
    }
}
