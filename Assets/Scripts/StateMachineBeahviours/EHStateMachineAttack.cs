using System;
using System.Collections;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo.Characters;
using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.StateMachine
{
    public class EHStateMachineAttack : StateMachineBehaviour
    {
        [SerializeField]
        private float CustomSpeed;
        
        protected EHPlayableCharacter AssociatedCharacter;

        public override void OnStateEnter(Animator animator, AnimatorStateInfo StateInfo, int LayerIndex)
        {
            base.OnStateEnter(animator, StateInfo, LayerIndex);
            if (!AssociatedCharacter)
            {
                AssociatedCharacter = animator.GetComponent<EHPlayableCharacter>();
            }

            AssociatedCharacter.CheckOpponentDirection(true);
            AssociatedCharacter.IsAttacking = true;
        }

        public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            base.OnStateExit(animator, stateInfo, layerIndex);
            if (!AssociatedCharacter)
            {
                return;
            }

            AssociatedCharacter.IsAttacking = false;
        }
    }
}

