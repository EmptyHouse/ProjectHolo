using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.AI
{
    [CreateAssetMenu(fileName = "DashBackState", menuName = "AI/DashBackState", order = 1)]
    public class EHAIDashBackFromOpponent : EHAIState
    {
        public override void OnStateEnter()
        {
            base.OnStateEnter();
            StateMachine.PerformDash(false);
        }
    }
}
