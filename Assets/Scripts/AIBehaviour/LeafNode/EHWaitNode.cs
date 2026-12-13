namespace ProjectHolo.AIBehaviour.LeafNode
{
    /// <summary>
    /// Holds an input (None by default) for a random MinFrames..MaxFrames, then succeeds. Use EAIInput.None to stand
    /// still, Forward/Back to walk, DownBack to crouch-block, etc.
    /// </summary>
    public class EHWaitNode : EHLeafNode
    {
        private readonly int MinFrames;
        private readonly int MaxFrames;
        private readonly EAIInput HeldInput;
        private int EndFrame;

        public EHWaitNode(string Name, int MinFrames, int MaxFrames, EAIInput HeldInput = EAIInput.None) : base(Name)
        {
            this.MinFrames = MinFrames;
            this.MaxFrames = MaxFrames;
            this.HeldInput = HeldInput;
        }

        protected override void OnEnter(EHAIContext Context)
        {
            EndFrame = Context.Frame + Context.RandomRange(MinFrames, MaxFrames + 1);
        }

        protected override ENodeStatus OnTick(EHAIContext Context)
        {
            if (Context.Frame >= EndFrame) return ENodeStatus.Success;
            Context.Output |= HeldInput;
            return ENodeStatus.Running;
        }
    }
}
