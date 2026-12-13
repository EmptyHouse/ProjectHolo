using System.Collections.Generic;

namespace ProjectHolo.AIBehaviour
{
    public enum ENodeStatus
    {
        Failure,
        Success,
        Running,
    }

    /// <summary>
    /// Base behavior tree node. Call Tick once per game frame from the parent. A node is "entered" the first time it is
    /// ticked after it last finished, and "exited" when it returns Success/Failure or is aborted by its parent.
    /// </summary>
    public abstract class EHAINode
    {
        // Shown in the debug path, e.g. "Gura > Neutral > Rush > Dash Forward"
        public string Name;
        public ENodeStatus LastStatus { get; private set; } = ENodeStatus.Failure;
        // True between OnEnter and OnExit
        public bool IsActive { get; private set; }
        public readonly List<EHAINode> Children = new List<EHAINode>();

        protected EHAINode(string Name)
        {
            this.Name = string.IsNullOrEmpty(Name) ? GetType().Name : Name;
        }

        public ENodeStatus Tick(EHAIContext Context)
        {
            Context.PushNode(this);
            if (!IsActive)
            {
                IsActive = true;
                OnEnter(Context);
            }

            ENodeStatus Status = OnTick(Context);
            LastStatus = Status;
            if (Status == ENodeStatus.Running)
            {
                // The deepest running node is the end of the debug path
                if (Children.Count == 0) Context.RecordRunningPath();
            }
            else
            {
                IsActive = false;
                OnExit(Context);
            }
            Context.PopNode();
            return Status;
        }

        /// <summary>
        /// Stops this node and every running child without finishing them. Parents call this when they switch away
        /// from a branch that is still running (for example a higher priority branch interrupting a lower one).
        /// </summary>
        public void Abort(EHAIContext Context)
        {
            if (!IsActive) return;
            foreach (EHAINode Child in Children)
            {
                Child.Abort(Context);
            }
            IsActive = false;
            OnExit(Context);
        }

        protected virtual void OnEnter(EHAIContext Context) { }
        protected abstract ENodeStatus OnTick(EHAIContext Context);
        protected virtual void OnExit(EHAIContext Context) { }

        public EHAINode AddChild(EHAINode Node)
        {
            Children.Add(Node);
            return this;
        }

        public override string ToString() => Name;
    }
}
