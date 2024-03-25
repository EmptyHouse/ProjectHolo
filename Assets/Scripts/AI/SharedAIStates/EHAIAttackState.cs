using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace EmptyHouseGames.ProjectHolo.AI
{
    
    [CreateAssetMenu(fileName = "AttackState", menuName = "AI/AttackState", order = 1)]
    public class EHAIAttackState : EHAIState
    {
        [Serializable]
        private struct FAttackWeight
        {
            public float Weight;
            public EHBaseController.EButtonInput AttackButton;
        }
        
        [SerializeField]
        private FAttackWeight[] AttackWeights;
        private float TotalWeight;

        public override void InitializeState(EHAIStateMachine StateMachine)
        {
            base.InitializeState(StateMachine);
            TotalWeight = 0;
            foreach (FAttackWeight AttackWeight in AttackWeights)
            {
                TotalWeight += AttackWeight.Weight;
            }
        }

        public override void OnStateEnter()
        {
            base.OnStateEnter();
            FAttackWeight Attack = GetRandomAttack();
            StateMachine.PerformAction(Attack.AttackButton);
            StateMachine.PerformAction(EHBaseController.EButtonInput.None, 2);
        }

        private FAttackWeight GetRandomAttack()
        {
            float RandValue = Random.Range(0, TotalWeight);
            foreach (FAttackWeight Weight in AttackWeights)
            {
                RandValue -= Weight.Weight;
                if (RandValue <= 0) return Weight;
            }

            return AttackWeights[0];
        }
    }
}

