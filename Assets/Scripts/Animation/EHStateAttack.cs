using System.Collections;
using System.Collections.Generic;
using UnityEngine;
[CreateAssetMenu(fileName = "ActorState", menuName = "StateMachine/AttackState", order = 1)]
public class EHStateAttack : EHState
{
    [SerializeField] private bool BlockBurst;
    
    public override void OnStateEnter()
    {
        base.OnStateEnter();
        EHPlayableCharacter Character = (EHPlayableCharacter)StateMachine.GetAssociatedActor();
        Character.CheckOpponentDirection();
        Character.IsAttacking = true;
    }

    public override void OnStateExit()
    {
        base.OnStateExit();
        EHPlayableCharacter Character = (EHPlayableCharacter)StateMachine.GetAssociatedActor();
        Character.IsAttacking = false;
    }
}
