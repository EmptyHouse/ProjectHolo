namespace ProjectHolo.AIBehaviour.LeafNode
{
    /// <summary>
    /// Condition that succeeds Percent% of the time, but only re-rolls once every Frames frames and returns the same
    /// answer in between. A plain random check inside a Priority node is re-rolled every frame, so even a 10% chance
    /// passes within a few frames; this keeps a 30% burst chance meaning "30% per combo" instead.
    /// </summary>
    public class EHRollEveryNode : EHLeafNode
    {
        private readonly float Percent;
        private readonly int Frames;
        private int NextRollFrame = int.MinValue;
        private bool LastResult;

        public EHRollEveryNode(string Name, float Percent, int Frames) : base(Name)
        {
            this.Percent = Percent;
            this.Frames = Frames;
        }

        protected override ENodeStatus OnTick(EHAIContext Context)
        {
            if (Context.Frame >= NextRollFrame)
            {
                LastResult = Context.Roll(Percent);
                NextRollFrame = Context.Frame + Frames;
            }
            return LastResult ? ENodeStatus.Success : ENodeStatus.Failure;
        }
    }
}
