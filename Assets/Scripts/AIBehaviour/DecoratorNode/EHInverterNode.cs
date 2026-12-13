namespace ProjectHolo.AIBehaviour.DecoratorNode
{
    /// <summary>Swaps the child's Success and Failure. Running passes through.</summary>
    public class EHInverterNode : EHDecoratorNode
    {
        public EHInverterNode(string Name, EHAINode Child) : base(Name, Child) { }

        protected override ENodeStatus OnTick(EHAIContext Context)
        {
            ENodeStatus Status = Child.Tick(Context);
            if (Status == ENodeStatus.Running) return ENodeStatus.Running;
            return Status == ENodeStatus.Success ? ENodeStatus.Failure : ENodeStatus.Success;
        }
    }
}
