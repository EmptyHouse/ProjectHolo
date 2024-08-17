using Unity.VisualScripting;
using UnityEngine;

namespace ProjectHolo.AI
{
    public class EHAIBehaviorTree : ScriptableObject
    {
        [SerializeField] private float TickRate;
        [SerializeField] private EHAIBehaviourNode RootNode;
        private EHAIController2_0 OwningController;

        public void InitializeBehaviorTree(EHAIController2_0 Controller)
        {
            OwningController = Controller;
        }

        public void TickBehaviorTree()
        {
            
            RootNode.Evaluate();
        }
        
        #region perform actions

        public void PerformAction(EHBaseController.EButtonInput ButtonInput, int Delay = 0)
        {
            
        }

        public void PerformLightAttack(int Delay = 0)
        {
            PerformAction(EHBaseController.EButtonInput.Light, Delay);
            PerformAction(EHBaseController.EButtonInput.None, Delay + 1);
        }

        public void PerformMediumAttack(int Delay = 0)
        {
            PerformAction(EHBaseController.EButtonInput.Medium, Delay);
            PerformAction(EHBaseController.EButtonInput.None, Delay + 1);
        }

        public void PerformHeavyAttack(int Delay = 0)
        {
            PerformAction(EHBaseController.EButtonInput.Heavy, Delay);
            PerformAction(EHBaseController.EButtonInput.None, Delay + 1);
        }

        public void PerformSpecialAttack(int Delay = 0)
        {
            PerformAction(EHBaseController.EButtonInput.Light, Delay);
            PerformAction(EHBaseController.EButtonInput.None, Delay + 1);
        }

        public void PerformGrab(int Delay = 0)
        {
            PerformAction(EHBaseController.EButtonInput.Light | EHBaseController.EButtonInput.Special, Delay);
            PerformAction(EHBaseController.EButtonInput.None, Delay + 1);
        }

        public void PerformDash(int Delay = 0)
        {
            PerformAction(EHBaseController.EButtonInput.Medium | EHBaseController.EButtonInput.Heavy, Delay);
            PerformAction(EHBaseController.EButtonInput.None, Delay + 1);
        }
        #endregion
    }

}
