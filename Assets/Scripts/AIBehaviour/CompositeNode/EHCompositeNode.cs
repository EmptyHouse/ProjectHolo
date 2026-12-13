namespace ProjectHolo.AIBehaviour.CompositeNode
{
    public abstract class EHCompositeNode : EHAINode
    {
        protected EHCompositeNode(string Name, EHAINode[] Nodes) : base(Name)
        {
            if (Nodes == null) return;
            foreach (EHAINode Node in Nodes) AddChild(Node);
        }
    }
}
