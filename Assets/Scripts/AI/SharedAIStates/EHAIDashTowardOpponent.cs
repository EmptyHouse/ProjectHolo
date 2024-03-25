using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.AI
{
    [CreateAssetMenu(fileName = "DashForwardState", menuName = "AI/DashForwardState", order = 1)]
    public class EHAIDashTowardOpponent : EHAIState
    {
        public override void OnStateEnter()
        {
            base.OnStateEnter();
            StateMachine.PerformDash(true);
        }
    }
}


