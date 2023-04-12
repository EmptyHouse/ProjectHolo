using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHPauseScreen : EHBaseScene
{
    
    
    public void OnResumePressed()
    {
        EHLocalGameMode LocalGameMode = (EHLocalGameMode) EHGameInstance.Instance.GameMode;
        LocalGameMode.PauseGame();
    }

    public void OnQuitPressed()
    {
        //EHGameInstance.Instance.LoadLevel();
    }
}
