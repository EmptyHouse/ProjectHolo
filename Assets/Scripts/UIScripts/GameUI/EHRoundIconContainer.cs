using System.Collections;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo.UI;
using UnityEngine;

public class EHRoundIconContainer : MonoBehaviour
{
    [SerializeField]
    private int TotalRounds = 1;
    
    [SerializeField]
    private EHRoundIcon[] RoundIconList;
    
    #region monobehaviour methods

    private void OnValidate()
    {
        SetTotalRoundsForSet(TotalRounds);       
    }
    #endregion monobehaviour methods
    
    public void SetTotalRoundsForSet(int RoundCount)
    {
        for (int i = 0; i < RoundIconList.Length; ++i)
        {
            RoundIconList[i].gameObject.SetActive(i < TotalRounds);
        }
    }

    public void SetRoundsWon(int RoundsWon)
    {
        for (int i = 0; i < RoundIconList.Length; ++i)
        {
            RoundIconList[i].SetRoundIconWon(i < RoundsWon);
        }
    }
}
