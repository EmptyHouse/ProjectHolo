namespace ProjectHolo.AIBehaviour.DecoratorNode
{
    public class HEInverterNode : EHAINode
    {
        public override ENodeStatus ProcessNode()
        {
            ENodeStatus ChildStatus = ActiveChild.ProcessNode();
            if (ChildStatus == ENodeStatus.Running) return ENodeStatus.Running;

            return ChildStatus == ENodeStatus.Success ? ENodeStatus.Success : ENodeStatus.Failure;
        }
    }
}