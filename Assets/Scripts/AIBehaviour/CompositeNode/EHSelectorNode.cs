namespace ProjectHolo.AIBehaviour.CompositeNode
{
    /// <summary>
    /// Tries children in order until one succeeds (fallback). A running child keeps running on later ticks; earlier
    /// children are not re-checked until the selector finishes. Use EHPriorityNode when earlier children should
    /// interrupt.
    /// </summary>
    public class EHSelectorNode : EHCompositeNode
    {
        private int CurrentIndex;

        public EHSelectorNode(string Name, params EHAINode[] Nodes) : base(Name, Nodes) { }

        protected override void OnEnter(EHAIContext Context)
        {
            CurrentIndex = 0;
        }

        protected override ENodeStatus OnTick(EHAIContext Context)
        {
            while (CurrentIndex < Children.Count)
            {
                ENodeStatus Status = Children[CurrentIndex].Tick(Context);
                if (Status != ENodeStatus.Failure) return Status;
                ++CurrentIndex;
            }
            return ENodeStatus.Failure;
        }
    }
}
