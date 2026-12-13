namespace ProjectHolo.AIBehaviour.LeafNode.SharedNodes
{
    /// <summary>One step of an input sequence: hold Input for Frames frames.</summary>
    public readonly struct FAIInputStep
    {
        public readonly EAIInput Input;
        public readonly int Frames;

        public FAIInputStep(EAIInput Input, int Frames)
        {
            this.Input = Input;
            this.Frames = Frames < 1 ? 1 : Frames;
        }

        public static implicit operator FAIInputStep((EAIInput Input, int Frames) Step) => new FAIInputStep(Step.Input, Step.Frames);
    }

    /// <summary>
    /// Plays a fixed list of facing-relative inputs, one step after another, then succeeds. Used for button presses,
    /// motion inputs (QCF, QCB, HCF), dashes and jumps. Directions are converted using the facing on each frame, so a
    /// motion started before a side switch still comes out right for the new side.
    /// </summary>
    public class EHInputSequenceNode : EHLeafNode
    {
        private readonly FAIInputStep[] Steps;
        private int StepIndex;
        private int FramesIntoStep;

        public EHInputSequenceNode(string Name, params FAIInputStep[] Steps) : base(Name)
        {
            this.Steps = Steps;
        }

        protected override void OnEnter(EHAIContext Context)
        {
            StepIndex = 0;
            FramesIntoStep = 0;
        }

        protected override ENodeStatus OnTick(EHAIContext Context)
        {
            if (StepIndex >= Steps.Length) return ENodeStatus.Success;
            Context.Output |= Steps[StepIndex].Input;
            if (++FramesIntoStep >= Steps[StepIndex].Frames)
            {
                ++StepIndex;
                FramesIntoStep = 0;
            }
            // Report Running on the frame the last input is written; succeed on the next tick
            return ENodeStatus.Running;
        }
    }
}
