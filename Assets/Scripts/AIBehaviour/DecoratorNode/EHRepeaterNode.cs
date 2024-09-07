namespace ProjectHolo.AIBehaviour.DecoratorNode
{
    public class EHRepeaterNode : EHDecoratorNode
    {
        public override ENodeStatus ProcessNode()
        {
            ENodeStatus ChildStatus = ActiveChild.ProcessNode();
            if (ChildStatus == ENodeStatus.Running) return ENodeStatus.Running;
            ActiveChild.OnEndNodeProcess();
            ActiveChild.OnBeginNodeProcess(Context);
            return ENodeStatus.Running;
        }
    }
}