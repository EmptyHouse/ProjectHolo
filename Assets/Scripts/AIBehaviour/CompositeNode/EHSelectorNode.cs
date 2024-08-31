namespace ProjectHolo.AIBehaviour.CompositeNode
{
    public class EHSelectorNode : EHCompositeNode
    {
        public override ENodeStatus ProcessNode()
        {
            ENodeStatus ChildStatus = ActiveChild.ProcessNode();
            if (ChildStatus == ENodeStatus.Running)
            {
                return ENodeStatus.Running;
            }
            if (ChildStatus == ENodeStatus.Success)
            {
                SetActiveChild(-1);
                return ENodeStatus.Success;
            }
            SetActiveChild(ActiveChildIndex + 1);
            if (ActiveChild == null)
            {
                return ENodeStatus.Failure;
            }
            return ENodeStatus.Running;
        }
    }
}