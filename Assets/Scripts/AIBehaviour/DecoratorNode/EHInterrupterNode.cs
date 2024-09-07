using UnityEngine.Events;

namespace ProjectHolo.AIBehaviour.DecoratorNode
{
    public class EHInterrupterNode : EHDecoratorNode
    {
        private bool IsInterrupted;
        private ENodeStatus InterruptedStatus;
        private UnityAction<ENodeStatus> InterrupterEvent;

        public EHInterrupterNode(UnityAction<ENodeStatus> InterrupterEvent)
        {
            this.InterrupterEvent = InterrupterEvent;
        }

        public override void OnBeginNodeProcess(EHBlackboard Context)
        {
            base.OnBeginNodeProcess(Context);
            IsInterrupted = false;
        }

        public override ENodeStatus ProcessNode()
        {
            if (IsInterrupted)
            {
                return InterruptedStatus;
            }

            ENodeStatus ChildStatus = ActiveChild.ProcessNode();
            return ChildStatus;
        }

        public void OnNodeInterrupted(ENodeStatus Status)
        {
            IsInterrupted = true;
            InterruptedStatus = Status;
        }

    }
}