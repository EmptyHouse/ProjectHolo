namespace ProjectHolo.AIBehaviour.LeafNode.SharedNodes
{
    public enum EAIBlockHeight
    {
        // Crouch-block, but stand when the opponent is in the air (jump-ins hit overhead)
        Auto,
        High,
        Low,
    }

    /// <summary>
    /// Holds block for a random MinFrames..MaxFrames, then succeeds. Holds away from where the opponent is (not our
    /// facing), so cross-ups are blocked the right way.
    /// </summary>
    public class EHBlockNode : EHLeafNode
    {
        private readonly int MinFrames;
        private readonly int MaxFrames;
        private readonly EAIBlockHeight Height;
        private int EndFrame;

        public EHBlockNode(string Name, int MinFrames, int MaxFrames, EAIBlockHeight Height = EAIBlockHeight.Auto) : base(Name)
        {
            this.MinFrames = MinFrames;
            this.MaxFrames = MaxFrames;
            this.Height = Height;
        }

        protected override void OnEnter(EHAIContext Context)
        {
            EndFrame = Context.Frame + Context.RandomRange(MinFrames, MaxFrames + 1);
        }

        protected override ENodeStatus OnTick(EHAIContext Context)
        {
            if (Context.Frame >= EndFrame) return ENodeStatus.Success;
            Context.Output |= GetBlockInput(Context, Height);
            return ENodeStatus.Running;
        }

        public static EAIInput GetBlockInput(EHAIContext Context, EAIBlockHeight Height)
        {
            EAIInput Input = Context.AwayFromOpponent();
            bool Crouch = Height == EAIBlockHeight.Low || (Height == EAIBlockHeight.Auto && !Context.Opponent.InAir);
            if (Crouch) Input |= EAIInput.Down;
            return Input;
        }
    }
}
