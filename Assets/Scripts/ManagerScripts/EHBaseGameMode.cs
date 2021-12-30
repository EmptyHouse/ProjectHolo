using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.Core
{
    public class EHBaseGameMode : MonoBehaviour
    {
        protected EHGameState GameState;

        protected virtual void Start()
        {
            GameState = EHGameInstance.Instance.GameState;
        }

        protected virtual void FixedUpdate()
        {
        }
    }
}

