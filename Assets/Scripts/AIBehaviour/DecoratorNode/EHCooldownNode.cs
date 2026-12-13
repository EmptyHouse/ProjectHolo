namespace ProjectHolo.AIBehaviour.DecoratorNode
{
    /// <summary>
    /// After the child has been used, fails without running it for a random MinFrames..MaxFrames. "Used" means the
    /// child succeeded, or started running and then finished or was interrupted; a child that fails on its first tick
    /// (its condition didn't hold) does not start the cooldown. Stops a CPU from spamming the same move.
    /// </summary>
    public class EHCooldownNode : EHDecoratorNode
    {
        private readonly int MinFrames;
        private readonly int MaxFrames;
        private int ReadyFrame = int.MinValue;
        private bool ChildStarted;

        public EHCooldownNode(string Name, int MinFrames, int MaxFrames, EHAINode Child) : base(Name, Child)
        {
            this.MinFrames = MinFrames;
            this.MaxFrames = MaxFrames;
        }

        protected override void OnEnter(EHAIContext Context)
        {
            ChildStarted = false;
        }

        protected override ENodeStatus OnTick(EHAIContext Context)
        {
            if (Context.Frame < ReadyFrame) return ENodeStatus.Failure;
            ENodeStatus Status = Child.Tick(Context);
            if (Status != ENodeStatus.Failure) ChildStarted = true;
            return Status;
        }

        protected override void OnExit(EHAIContext Context)
        {
            if (ChildStarted)
            {
                ReadyFrame = Context.Frame + Context.RandomRange(MinFrames, MaxFrames + 1);
            }
            ChildStarted = false;
        }

        public void ResetCooldown() => ReadyFrame = int.MinValue;
    }
}
