namespace ProjectHolo.AIBehaviour.CompositeNode
{
    public class EHSequencerNode : EHCompositeNode
    {
        public override ENodeStatus ProcessNode()
        {
            ENodeStatus ChildStatus = ActiveChild.ProcessNode();
            if (ChildStatus == ENodeStatus.Running)
            {
                return ENodeStatus.Running;
            }

            if (ChildStatus == ENodeStatus.Failure)
            {
                SetActiveChild(-1);
                return ENodeStatus.Failure;
            }

            SetActiveChild(ActiveChildIndex + 1);
            if (ActiveChild == null)
            {
                return ENodeStatus.Success;
            }

            return ENodeStatus.Running;
        }
    }
}