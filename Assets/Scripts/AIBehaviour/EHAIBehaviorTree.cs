namespace ProjectHolo.AIBehaviour
{
    /// <summary>
    /// Owns the root node and ticks it once per game frame. The root is normally a Priority node, so it re-checks its
    /// branches every frame and lets a more important branch (blocking, punishing) interrupt a running one.
    /// </summary>
    public class EHAIBehaviorTree
    {
        public readonly EHAINode RootNode;
        // The running path from last tick, e.g. "Gura > Neutral > Rush > Dash Forward"
        public string CurrentPath { get; private set; } = "";

        public EHAIBehaviorTree(EHAINode RootNode)
        {
            this.RootNode = RootNode;
        }

        public ENodeStatus Tick(EHAIContext Context)
        {
            Context.BeginTick();
            ENodeStatus Status = RootNode.Tick(Context);
            // Actions report Running on their last frame and finish on the next tick, so when the root finishes it
            // has written nothing this frame. Start the next action straight away instead of leaving a one frame gap
            // of no input (which would drop a block or reset a charge).
            if (Status != ENodeStatus.Running)
            {
                Context.BeginTick();
                Status = RootNode.Tick(Context);
            }
            CurrentPath = Context.RunningPath;
            return Status;
        }

        /// <summary>Stops everything that is running, e.g. when a new round starts.</summary>
        public void Reset(EHAIContext Context)
        {
            RootNode.Abort(Context);
            CurrentPath = "";
        }
    }
}
