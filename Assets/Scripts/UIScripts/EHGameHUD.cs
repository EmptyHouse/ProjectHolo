using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class EHGameHUD : EHBaseHUD
{
    public EHHealthBar[] HealthBars;

    public override void InitializeHUD(GameConfig gameConfig)
    {
        for (int i = 0; i < gameConfig.PlayerConfigs.Length; i++)
        {
            if (HealthBars.Length > i)
            {
                HealthBars[i].InitializeHealthBar(gameConfig.PlayerConfigs[i].CharacterController.CharacterToSpawn);
            }
        }
    }
}
