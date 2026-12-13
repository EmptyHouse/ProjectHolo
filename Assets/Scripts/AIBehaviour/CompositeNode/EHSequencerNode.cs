namespace ProjectHolo.AIBehaviour.CompositeNode
{
    /// <summary>
    /// Runs children in order. Fails as soon as one fails, succeeds when all have succeeded. A running child keeps
    /// running on later ticks, so a sequence of actions plays out over several frames.
    /// </summary>
    public class EHSequencerNode : EHCompositeNode
    {
        private int CurrentIndex;

        public EHSequencerNode(string Name, params EHAINode[] Nodes) : base(Name, Nodes) { }

        protected override void OnEnter(EHAIContext Context)
        {
            CurrentIndex = 0;
        }

        protected override ENodeStatus OnTick(EHAIContext Context)
        {
            while (CurrentIndex < Children.Count)
            {
                ENodeStatus Status = Children[CurrentIndex].Tick(Context);
                if (Status != ENodeStatus.Success) return Status;
                ++CurrentIndex;
            }
            return ENodeStatus.Success;
        }
    }
}
