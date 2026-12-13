using UnityEngine;

using EmptyHouseGames.ProjectHolo.Characters;

namespace EmptyHouseGames.ProjectHolo.Animation
{
    [CreateAssetMenu(fileName = "ActorState", menuName = "StateMachine/AttackState", order = 1)]
    public class EHStateAttack : EHState
    {
    
    
        public override void OnStateEnter()
        {
            base.OnStateEnter();
            EHPlayableCharacter Character = (EHPlayableCharacter)StateMachine.GetAssociatedActor();
            if (!Character.MovementComponent.r_IsInAir) Character.CheckOpponentDirection(true);
            Character.IsAttacking = true;
        }

        public override void OnStateExit()
        {
            base.OnStateExit();
            EHPlayableCharacter Character = (EHPlayableCharacter)StateMachine.GetAssociatedActor();
            Character.IsAttacking = false;
        }
    }
}

