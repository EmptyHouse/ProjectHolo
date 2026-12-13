namespace ProjectHolo.AIBehaviour.LeafNode.SharedNodes
{
    /// <summary>
    /// Holds HeldInput (e.g. DownBack, which crouch-blocks while charging) until ChargedDirection (Back, Down or
    /// both) has been held for ChargeFrames in a row, then succeeds. The charge carries over from earlier leaves that held the same direction (crouch-blocking charges
    /// DownBack), so it can finish immediately. Fails if it takes longer than MaxFrames.
    /// </summary>
    public class EHHoldChargeNode : EHLeafNode
    {
        private readonly EAIInput HeldInput;
        private readonly EAIInput ChargedDirection;
        private readonly int ChargeFrames;
        private readonly int MaxFrames;
        private int StartFrame;

        public EHHoldChargeNode(string Name, EAIInput HeldInput, EAIInput ChargedDirection, int ChargeFrames, int MaxFrames) : base(Name)
        {
            this.HeldInput = HeldInput;
            this.ChargedDirection = ChargedDirection;
            this.ChargeFrames = ChargeFrames;
            this.MaxFrames = MaxFrames;
        }

        protected override void OnEnter(EHAIContext Context)
        {
            StartFrame = Context.Frame;
        }

        protected override ENodeStatus OnTick(EHAIContext Context)
        {
            if (IsCharged(Context)) return ENodeStatus.Success;
            if (Context.Frame - StartFrame > MaxFrames) return ENodeStatus.Failure;
            Context.Output |= HeldInput;
            return ENodeStatus.Running;
        }

        private bool IsCharged(EHAIContext Context)
        {
            bool NeedsBack = (ChargedDirection & EAIInput.Back) != 0;
            bool NeedsDown = (ChargedDirection & EAIInput.Down) != 0;
            return (!NeedsBack || Context.BackHeldFrames >= ChargeFrames) &&
                   (!NeedsDown || Context.DownHeldFrames >= ChargeFrames);
        }
    }
}
