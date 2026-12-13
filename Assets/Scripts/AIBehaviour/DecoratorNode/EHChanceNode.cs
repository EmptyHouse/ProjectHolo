namespace ProjectHolo.AIBehaviour.DecoratorNode
{
    /// <summary>
    /// Rolls once when entered: Percent% of the time it runs the child, otherwise it fails. Re-rolls every time it is
    /// entered again, so in a Priority node it is re-rolled each tick until it passes.
    /// </summary>
    public class EHChanceNode : EHDecoratorNode
    {
        private readonly float Percent;
        private bool Passed;

        public EHChanceNode(string Name, float Percent, EHAINode Child) : base(Name, Child)
        {
            this.Percent = Percent;
        }

        protected override void OnEnter(EHAIContext Context)
        {
            Passed = Context.Roll(Percent);
        }

        protected override ENodeStatus OnTick(EHAIContext Context)
        {
            return Passed ? Child.Tick(Context) : ENodeStatus.Failure;
        }
    }
}
