using EmptyHouseGames.ProjectHolo.Controllers;
using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.AI
{
    [CreateAssetMenu(fileName = "IdleState", menuName = "AI/IdleState", order = 1)]
    public class EHAIIdleState : EHAIState
    {
        public override void OnStateEnter()
        {
            base.OnStateEnter();
            StateMachine.PerformAction(EHBaseController.EButtonInput.None);
        }
    }

    public class EHAIWalkForwardState : EHAIState
    {
        public override void OnStateEnter()
        {
            
        }
    }
}

