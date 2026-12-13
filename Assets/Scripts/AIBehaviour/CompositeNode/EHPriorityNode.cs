namespace ProjectHolo.AIBehaviour.CompositeNode
{
    /// <summary>
    /// Reactive selector. Every tick it tries children from the first, so a higher priority child that becomes valid
    /// interrupts (aborts) a lower one that was running. Put reactions (block, punish, burst) first and neutral play
    /// last.
    /// </summary>
    public class EHPriorityNode : EHCompositeNode
    {
        private int RunningIndex = -1;

        public EHPriorityNode(string Name, params EHAINode[] Nodes) : base(Name, Nodes) { }

        protected override void OnEnter(EHAIContext Context)
        {
            RunningIndex = -1;
        }

        protected override ENodeStatus OnTick(EHAIContext Context)
        {
            for (int i = 0; i < Children.Count; ++i)
            {
                ENodeStatus Status = Children[i].Tick(Context);
                if (Status == ENodeStatus.Failure) continue;

                if (RunningIndex > i)
                {
                    Children[RunningIndex].Abort(Context);
                }
                RunningIndex = Status == ENodeStatus.Running ? i : -1;
                return Status;
            }
            RunningIndex = -1;
            return ENodeStatus.Failure;
        }

        protected override void OnExit(EHAIContext Context)
        {
            RunningIndex = -1;
        }
    }
}
