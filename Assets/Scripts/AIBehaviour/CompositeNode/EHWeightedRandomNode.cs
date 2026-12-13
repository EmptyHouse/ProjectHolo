using System.Collections.Generic;

namespace ProjectHolo.AIBehaviour.CompositeNode
{
    /// <summary>
    /// Picks one child at random by weight when entered and runs it to the end; returns that child's result. If the
    /// picked child fails on its first tick (its condition didn't hold), another is picked the same tick, so the node
    /// only fails when none of the options can start.
    /// </summary>
    public class EHWeightedRandomNode : EHCompositeNode
    {
        private readonly List<float> Weights = new List<float>();
        private readonly List<int> NotTried = new List<int>();
        private int CurrentIndex = -1;
        private bool CurrentHasTicked;

        public EHWeightedRandomNode(string Name, params (float Weight, EHAINode Node)[] Options) : base(Name, null)
        {
            foreach ((float Weight, EHAINode Node) in Options)
            {
                AddChild(Node);
                Weights.Add(Weight);
            }
        }

        protected override void OnEnter(EHAIContext Context)
        {
            NotTried.Clear();
            for (int i = 0; i < Children.Count; ++i) NotTried.Add(i);
            PickNext(Context);
        }

        protected override ENodeStatus OnTick(EHAIContext Context)
        {
            while (CurrentIndex >= 0)
            {
                ENodeStatus Status = Children[CurrentIndex].Tick(Context);
                bool FailedOnFirstTick = Status == ENodeStatus.Failure && !CurrentHasTicked;
                CurrentHasTicked = true;
                if (!FailedOnFirstTick) return Status;
                PickNext(Context);
            }
            return ENodeStatus.Failure;
        }

        private void PickNext(EHAIContext Context)
        {
            CurrentIndex = -1;
            CurrentHasTicked = false;
            float Total = 0f;
            foreach (int Index in NotTried) Total += Weights[Index];
            if (NotTried.Count == 0 || Total <= 0f) return;

            float Pick = Context.RandomValue() * Total;
            int Chosen = NotTried[NotTried.Count - 1];
            foreach (int Index in NotTried)
            {
                Pick -= Weights[Index];
                if (Pick <= 0f)
                {
                    Chosen = Index;
                    break;
                }
            }
            NotTried.Remove(Chosen);
            CurrentIndex = Chosen;
        }
    }
}
