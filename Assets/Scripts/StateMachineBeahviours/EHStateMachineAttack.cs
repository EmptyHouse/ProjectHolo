using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EmptyHouseGames.StateMachine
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
        }
    }
}

