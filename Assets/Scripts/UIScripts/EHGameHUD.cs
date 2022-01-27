using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class EHGameHUD : EHBaseHUD
{
    private const int FramesPerSecond = 60;
    public EHHealthBar[] HealthBars;
    public Text TimerText;

    public override void InitializeGameHUD(EHMatchConfig gameConfig)
    {
        for (int i = 0; i < gameConfig.PlayerConfigs.Length; i++)
        {
            if (HealthBars.Length > i)
            {
                HealthBars[i].InitializeHealthBar(EHGameInstance.Instance.GameState.GetPlayerControllerByIndex(i).PossessedCharacter);
            }
        }
    }

    #region override methods
    public override void TickHUD()
    {
        base.TickHUD();
        UpdateTimerText();
        
    }
    #endregion override methods

    private void UpdateTimerText()
    {
        int TicksRemaining = EHGameInstance.Instance.GameState.TicksRemaining;
        int SecondsRemaining = (TicksRemaining + FramesPerSecond - 1) / FramesPerSecond; //This equation is used to ceil our int value
        TimerText.text = SecondsRemaining.ToString("00");
    }
}
