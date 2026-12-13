namespace ProjectHolo.AIBehaviour.DecoratorNode
{
    /// <summary>
    /// Runs the child again each time it finishes. With a Count it succeeds after that many runs; with Count &lt; 0 it
    /// repeats forever. Fails if the child fails.
    /// </summary>
    public class EHRepeaterNode : EHDecoratorNode
    {
        private readonly int Count;
        private int RunsDone;

        public EHRepeaterNode(string Name, int Count, EHAINode Child) : base(Name, Child)
        {
            this.Count = Count;
        }

        protected override void OnEnter(EHAIContext Context)
        {
            RunsDone = 0;
        }

        protected override ENodeStatus OnTick(EHAIContext Context)
        {
            ENodeStatus Status = Child.Tick(Context);
            if (Status != ENodeStatus.Success) return Status;
            ++RunsDone;
            return Count >= 0 && RunsDone >= Count ? ENodeStatus.Success : ENodeStatus.Running;
        }
    }
}
